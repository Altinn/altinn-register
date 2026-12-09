using System.Net;
using Altinn.Authorization.TestUtils.Http;
using Altinn.Register.Contracts;
using Altinn.Register.Core.Parties;
using Altinn.Register.TestUtils.TestData;

namespace Altinn.Register.IntegrationTests.Party;

/// <summary>
/// Display names stored in all caps are formatted on the way out of the v2 API,
/// and returned as stored by the v1 API (altinn-register#963). The formatting
/// rules themselves are tested in <c>PartyDisplayNameFormatterTests</c>; these
/// tests check that the v2 mapping applies them with the right kind of party.
/// </summary>
public class DisplayNameFormattingTests
    : IntegrationTestBase
{
    // "AS" is a legal entity suffix for organizations, but not for persons, so
    // the same name tells whether the mapping passed the right kind of party.
    private const string StoredName = "KARI AS";

    [Fact]
    public async Task V2_Person_FormatsAllCapsDisplayName()
    {
        var person = await Setup((uow, ct) => uow.CreatePerson(name: PersonName.Create("KARI", "AS"), cancellationToken: ct));
        person.DisplayName.Value.ShouldBe(StoredName);

        var response = await HttpClient.GetAsync($"register/api/v2/internal/parties/{person.PartyUuid.Value}", CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var content = await response.ShouldHaveJsonContent<Contracts.Party>();
        content.ShouldBeOfType<Person>();
        content.DisplayName.Value.ShouldBe("Kari As");
    }

    [Fact]
    public async Task V2_Organization_FormatsAllCapsDisplayName()
    {
        var org = await Setup((uow, ct) => uow.CreateOrg(name: StoredName, cancellationToken: ct));

        var response = await HttpClient.GetAsync($"register/api/v2/internal/parties/{org.PartyUuid.Value}", CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var content = await response.ShouldHaveJsonContent<Contracts.Party>();
        content.ShouldBeOfType<Organization>();
        content.DisplayName.Value.ShouldBe("Kari AS");
    }

    [Fact]
    public async Task V2_Organization_KeepsCasedDisplayName()
    {
        var org = await Setup((uow, ct) => uow.CreateOrg(name: "iPhone Reparasjon AS", cancellationToken: ct));

        var response = await HttpClient.GetAsync($"register/api/v2/internal/parties/{org.PartyUuid.Value}", CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var content = await response.ShouldHaveJsonContent<Contracts.Party>();
        content.DisplayName.Value.ShouldBe("iPhone Reparasjon AS");
    }

    [Fact]
    public async Task V2_DisplayNameNotRequested_IsNotIncluded()
    {
        var org = await Setup((uow, ct) => uow.CreateOrg(name: StoredName, cancellationToken: ct));

        var response = await HttpClient.GetAsync($"register/api/v2/internal/parties/{org.PartyUuid.Value}?fields=identifiers", CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var content = await response.ShouldHaveJsonContent<Contracts.Party>();
        content.Uuid.ShouldBe(org.PartyUuid.Value);
        content.DisplayName.ShouldBeUnset();
    }

    [Fact]
    public async Task V1_Organization_ReturnsStoredName()
    {
        var org = await Setup((uow, ct) => uow.CreateOrg(name: StoredName, cancellationToken: ct));

        using var request = new HttpRequestMessage(HttpMethod.Get, $"register/api/v1/parties/{org.PartyId.Value}")
            .WithOrganizationToken(org.OrganizationIdentifier.Value!, orgCode: "ttd")
            .WithPlatformToken();

        var response = await HttpClient.SendAsync(request, CancellationToken);

        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var actual = await response.ShouldHaveJsonContent<Contracts.V1.Party>();
        actual.Name.ShouldBe(StoredName);
        actual.Organization.ShouldNotBeNull().Name.ShouldBe(StoredName);
    }
}
