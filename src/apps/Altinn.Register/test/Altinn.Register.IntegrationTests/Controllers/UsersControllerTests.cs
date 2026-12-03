using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Altinn.Authorization.ModelUtils;
using Altinn.Authorization.ProblemDetails;
using Altinn.Authorization.TestUtils.Http;
using Altinn.Register.Contracts;
using Altinn.Register.Core.Errors;
using Altinn.Register.Core.Parties;
using Altinn.Register.Core.Parties.Records;
using Altinn.Register.Core.UnitOfWork;
using Altinn.Register.Models;
using Altinn.Register.TestUtils.TestData;
using Altinn.Urn;

namespace Altinn.Register.IntegrationTests.Controllers;

public class UsersControllerTests
    : IntegrationTestBase
{
    private const string EndpointUrl = "register/api/v2/internal/parties/self-identified";

    [Fact]
    public async Task GetOrCreate_IdPortenEmail_LookupHit_ReturnsExisting()
    {
        const string ExternalIdentity = "urn:altinn:person:idporten-email:dXNlckBleGFtcGxlLmNvbQ";
        const string Email = "user@example.com";

        var existing = await Setup((uow, ct) => uow.CreateSelfIdentifiedUser(
            type: SelfIdentifiedUserType.IdPortenEmail,
            email: Email,
            name: $"email:{Email}",
            cancellationToken: ct));

        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            ExternalIdentity = ExternalIdentity,
            UserName = Email,
            Email = Email,
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var body = await response.ShouldHaveJsonContent<SelfIdentifiedUser>();

        var existingUserId = existing.UserIds.CurrentValue;
        var existingUsername = existing.Usernames.CurrentValue;
        body.ShouldNotBeNull();
        body.User.Value!.UserId.Value.ShouldBe(existingUserId.Value);
        body.PartyId.Value.ShouldBe(existing.PartyId.Value);
        body.Uuid.ShouldBe(existing.PartyUuid.Value);
        body.User.Value.Username.Value.ShouldBe(existingUsername.Value);
        body.SelfIdentifiedUserType.Value.Value.ShouldBe(SelfIdentifiedUserType.IdPortenEmail);
        body.Email.Value.ShouldBe(Email);
        body.ExternalUrn.IsNull.ShouldBeFalse();
    }

    [Fact]
    public async Task GetOrCreate_IdPortenEmail_LookupMiss_CreatesUser()
    {
        const string ExternalIdentity = "urn:altinn:person:idporten-email:bmV3QGV4YW1wbGUuY29t";
        const string UserName = "epost:new@example.com";
        const string Email = "new@example.com";

        ExpectAccessManagementSelfIdentifiedUserCreate(
            partyUuid: FieldValue.Unset,
            partyId: FieldValue.Unset,
            userId: FieldValue.Unset,
            entityVariantType: "SI_EMAIL",
            displayName: Email,
            emailIdentifier: Email,
            externalUrn: PartyExternalRefUrn.IDPortenEmail.Create(UrnEncoded.Create(Email)));

        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            ExternalIdentity = ExternalIdentity,
            UserName = UserName,
            Email = Email,
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var body = await response.ShouldHaveJsonContent<SelfIdentifiedUser>();

        body.ShouldNotBeNull();
        body.User.Value!.UserId.Value.ShouldBe(body.PartyId.Value);
        body.User.Value.Username.IsNull.ShouldBeTrue();
        body.SelfIdentifiedUserType.Value.Value.ShouldBe(SelfIdentifiedUserType.IdPortenEmail);
        body.Email.Value.ShouldBe(Email);
        body.ExternalUrn.IsNull.ShouldBeFalse();
    }

    [Fact]
    public async Task GetOrCreate_IdPortenEmail_LookupMiss_WithUppercaseEmail_StoresLowercaseEmailAndExternalUrn()
    {
        const string UppercaseEmail = "UPPER@example.com";
        const string LowercaseEmail = "upper@example.com";
        var expectedExternalUrn = PartyExternalRefUrn.IDPortenEmail.Create(UrnEncoded.Create(LowercaseEmail));

        ExpectAccessManagementSelfIdentifiedUserCreate(
            partyUuid: FieldValue.Unset,
            partyId: FieldValue.Unset,
            userId: FieldValue.Unset,
            entityVariantType: "SI_EMAIL",
            displayName: LowercaseEmail,
            emailIdentifier: LowercaseEmail,
            externalUrn: expectedExternalUrn);

        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            ExternalIdentity = expectedExternalUrn.ToString(),
            UserName = $"epost:{LowercaseEmail}",
            Email = UppercaseEmail,
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var body = await response.ShouldHaveJsonContent<SelfIdentifiedUser>();

        body.ShouldNotBeNull();
        body.Email.Value.ShouldBe(LowercaseEmail);
        body.ExternalUrn.Value.ShouldBe(expectedExternalUrn);

        var stored = await Check(async (uow, ct) =>
            await uow.GetPartyPersistence()
                .GetPartyById(body.Uuid, PartyFieldIncludes.Party | PartyFieldIncludes.SelfIdentifiedUser, ct)
                .FirstAsync(ct));

        var storedSelfIdentifiedUser = stored.ShouldBeOfType<SelfIdentifiedUserRecord>();
        storedSelfIdentifiedUser.Email.Value.ShouldBe(LowercaseEmail);
        storedSelfIdentifiedUser.ExternalUrn.Value.ShouldBe(expectedExternalUrn);
    }

    [Fact]
    public async Task GetOrCreate_Educational_LookupMiss_CreatesUser_WithNullExternalUrn()
    {
        const string ExternalIdentity = "uidp-anonym:66a633c43ef2f656978f957532ce6d0de6f5e13f1e0618b37b4b2a70573e5551";
        const string UidpUserName = "uidp_newhash99x7";

        ExpectAccessManagementSelfIdentifiedUserCreate(
            partyUuid: FieldValue.Unset,
            partyId: FieldValue.Unset,
            userId: FieldValue.Unset,
            entityVariantType: "SI_EDU",
            displayName: UidpUserName,
            emailIdentifier: null,
            externalUrn: null);

        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.Educational,
            ExternalIdentity = ExternalIdentity,
            UserName = UidpUserName,
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var body = await response.ShouldHaveJsonContent<SelfIdentifiedUser>();

        body.ShouldNotBeNull();
        body.User.Value!.UserId.Value.ShouldBe(body.PartyId.Value);
        body.User.Value.Username.IsNull.ShouldBeTrue();
        body.Uuid.ShouldNotBe(Guid.Empty);
        body.DisplayName.Value.ShouldBe(UidpUserName);
        body.SelfIdentifiedUserType.Value.Value.ShouldBe(SelfIdentifiedUserType.Educational);
        body.ExternalUrn.IsNull.ShouldBeTrue();
        body.Email.IsNull.ShouldBeTrue();
    }

    [Fact]
    public async Task GetOrCreate_Educational_LookupHit_ReturnsExisting_WithNullExternalUrn()
    {
        const string ExternalIdentity = "uidp-anonym:33a633c47ef2f656978f957532ce6d0de6f5e13f1e0618b37b4b2a70573e5551";
        const string UidpUserName = "uidp_ej2krar0cl833";

        var existing = await Setup((uow, ct) => uow.CreateSelfIdentifiedUser(
            type: SelfIdentifiedUserType.Educational,
            extRef: ExternalIdentity,
            name: UidpUserName,
            cancellationToken: ct));

        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.Educational,
            ExternalIdentity = ExternalIdentity,
            UserName = UidpUserName,
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var body = await response.ShouldHaveJsonContent<SelfIdentifiedUser>();

        var existingUserId = existing.UserIds.CurrentValue;
        var existingUsername = existing.Usernames.CurrentValue;
        body.ShouldNotBeNull();
        body.User.Value!.UserId.Value.ShouldBe(existingUserId.Value);
        body.PartyId.Value.ShouldBe(existing.PartyId.Value);
        body.Uuid.ShouldBe(existing.PartyUuid.Value);
        body.User.Value.Username.Value.ShouldBe(existingUsername.Value);
        body.DisplayName.Value.ShouldBe(UidpUserName);
        body.SelfIdentifiedUserType.Value.Value.ShouldBe(SelfIdentifiedUserType.Educational);
        body.ExternalUrn.IsNull.ShouldBeTrue();
        body.Email.IsNull.ShouldBeTrue();
    }

    [Fact]
    public async Task GetOrCreate_MissingExternalIdentity_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            UserName = "user@example.com",
            Email = "user@example.com",
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);
        var problem = await response.ShouldHaveJsonContent<AltinnValidationProblemDetails>();
        problem.ErrorCode.ShouldBe(StdProblemDescriptors.ErrorCodes.ValidationError);
        problem.Errors.ShouldContain(e => e.ErrorCode == StdValidationErrors.Required.ErrorCode && e.Paths.Contains("/externalIdentity"));
    }

    [Fact]
    public async Task GetOrCreate_MissingUserName_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            ExternalIdentity = "urn:altinn:person:idporten-email:dXNlckBleGFtcGxlLmNvbQ",
            Email = "user@example.com",
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);
        var problem = await response.ShouldHaveJsonContent<AltinnValidationProblemDetails>();
        problem.ErrorCode.ShouldBe(StdProblemDescriptors.ErrorCodes.ValidationError);
        problem.Errors.ShouldContain(e => e.ErrorCode == StdValidationErrors.Required.ErrorCode && e.Paths.Contains("/userName"));
    }

    [Fact]
    public async Task GetOrCreate_IdPortenEmail_MissingEmail_ReturnsBadRequest()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl)
            .WithPlatformToken("unittest");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            ExternalIdentity = "urn:altinn:person:idporten-email:dXNlckBleGFtcGxlLmNvbQ",
            UserName = "user@example.com",
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.BadRequest);
        var problem = await response.ShouldHaveJsonContent<AltinnValidationProblemDetails>();
        problem.ErrorCode.ShouldBe(StdProblemDescriptors.ErrorCodes.ValidationError);
        problem.Errors.ShouldContain(e => e.ErrorCode == StdValidationErrors.Required.ErrorCode && e.Paths.Contains("/email"));
    }

    [Fact]
    public async Task GetOrCreate_Unauthorized_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, EndpointUrl);
        request.Headers.Authorization = new("Bearer", "bogus");
        request.Content = JsonContent.Create(new SelfIdentifiedUserCreateRequest
        {
            SelfIdentifiedUserType = SelfIdentifiedUserType.IdPortenEmail,
            ExternalIdentity = "urn:altinn:person:idporten-email:dXNlckBleGFtcGxlLmNvbQ",
            UserName = "user@example.com",
            Email = "user@example.com",
        });

        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
    }

    private void ExpectAccessManagementSelfIdentifiedUserCreate(
        FieldValue<Guid> partyUuid,
        FieldValue<uint> partyId,
        FieldValue<uint> userId,
        string entityVariantType,
        string displayName,
        string? emailIdentifier,
        PartyExternalRefUrn? externalUrn)
    {
        Guid? actualPartyUuid = null;

        FakeHttpHandlers.For<TempWorkarounds.AccessManagementClient>()
            .Expect(HttpMethod.Post, "/api/v1/internal/party")
            .Respond(async (FakeHttpRequestMessage request, CancellationToken cancellationToken) =>
            {
                request.Content.ShouldNotBeNull();

                using var json = await request.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken);
                var root = json!.RootElement;

                actualPartyUuid = root.GetProperty("PartyUuid").GetGuid();
                actualPartyUuid.Value.ShouldNotBe(Guid.Empty);
                if (partyUuid.HasValue)
                {
                    actualPartyUuid.Value.ShouldBe(partyUuid.Value);
                }

                var actualPartyId = root.GetProperty("PartyId").GetUInt32();
                actualPartyId.ShouldBeGreaterThan(0u);
                if (partyId.HasValue)
                {
                    actualPartyId.ShouldBe(partyId.Value);
                }

                var actualUserId = root.GetProperty("UserId").GetUInt32();
                actualUserId.ShouldBeGreaterThan(0u);
                if (userId.HasValue)
                {
                    actualUserId.ShouldBe(userId.Value);
                }

                root.GetProperty("EntityType").GetString().ShouldBe("Selvidentifisert");
                root.GetProperty("EntityVariantType").GetString().ShouldBe(entityVariantType);
                root.GetProperty("DisplayName").GetString().ShouldBe(displayName);
                root.GetProperty("EmailIdentifier").GetString().ShouldBe(emailIdentifier);
                root.GetProperty("ExternalUrn").GetString().ShouldBe(externalUrn?.ToString());

                return HttpStatusCode.OK;
            });

        FakeHttpHandlers.For<TempWorkarounds.AccessManagementClient>()
            .Expect(HttpMethod.Post, "/api/v1/internal/connections/selfidentifiedusers")
            .Respond((FakeHttpRequestMessage request) =>
            {
                var pathAndQuery = request.RequestUri?.PathAndQuery;
                pathAndQuery.ShouldEndWith($"/api/v1/internal/connections/selfidentifiedusers?from={actualPartyUuid}&to={actualPartyUuid}");

                return HttpStatusCode.OK;
            });
    }
}
