using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Altinn.Authorization.ProblemDetails;
using Altinn.Authorization.TestUtils.Http;
using Altinn.Register.Core.Errors;
using Altinn.Register.Core.Operations;
using Altinn.Register.TestUtils.TestData;
using Microsoft.Extensions.Configuration;

namespace Altinn.Register.IntegrationTests.Controllers;

public class OrganizationControllerTests
    : IntegrationTestBase
{
    [Fact]
    public async Task GetOrganization_ValidTokenRequestForExistingOrganization_ReturnsOrganization()
    {
        // Setup
        var org = await Setup((uow, ct) => uow.CreateOrg(cancellationToken: ct));
        var orgNo = org.OrganizationIdentifier.Value!;

        // Run test
        var response = await HttpClient.GetAsync($"register/api/v1/organizations/{orgNo}", TestContext.Current.CancellationToken);

        // Validate response
        await response.ShouldHaveStatusCode(HttpStatusCode.OK);
        var actual = await response.ShouldHaveJsonContent<Contracts.V1.Organization>();

        actual.ShouldNotBeNull();
        actual.OrgNumber.ShouldBe(orgNo.ToString());
    }

    [Fact]
    public async Task GetOrganization_ValidTokenRequestForNonExistingOrganization_ReturnsStatusNotFound()
    {
        // Setup
        var orgNo = await GetRequiredService<RegisterTestDataGenerator>().GetNewOrgNumber(TestContext.Current.CancellationToken);

        // Run test
        var response = await HttpClient.GetAsync($"register/api/v1/organizations/{orgNo}", TestContext.Current.CancellationToken);

        // Validate response
        await response.ShouldHaveStatusCode(HttpStatusCode.NotFound);
        var actual = await response.ShouldHaveJsonContent<AltinnProblemDetails>();

        actual.ShouldNotBeNull();
        actual.ErrorCode.ShouldBe(Problems.OrganizationNotFound.ErrorCode);
    }

    [Fact]
    public async Task GetOrganization_InvalidToken_ReturnsUnauthorized()
    {
        // Setup
        var orgNo = await GetRequiredService<RegisterTestDataGenerator>().GetNewOrgNumber(TestContext.Current.CancellationToken);

        // Run test
        var request = new HttpRequestMessage(HttpMethod.Get, $"register/api/v1/organizations/{orgNo}");
        request.Headers.Authorization = new("Bearer", "bogus");
        var response = await HttpClient.SendAsync(request, TestContext.Current.CancellationToken);

        // Validate response
        await response.ShouldHaveStatusCode(HttpStatusCode.Unauthorized);
    }
}
