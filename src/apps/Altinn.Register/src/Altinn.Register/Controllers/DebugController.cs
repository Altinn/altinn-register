using Altinn.Register.Conventions;
using Altinn.Register.PartyImport.Sire;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Altinn.Register.Controllers;

/// <summary>
/// Proxy to sire or freg for test environments.
/// </summary>
[ApiController]
[ApiVersion(0.0)]
[DevTestCondition]
[Authorize(Policy = "Debug")]
[Route("register/api/v{version:apiVersion}/debug")]
[ApiExplorerSettings(IgnoreApi = true)]
public class DebugController
    : ControllerBase
{
    /// <summary>
    /// Manually trigger one run of the SIRE import job (poll feed + enqueue commands).
    /// Useful for local testing without waiting for the 10-minute scheduled interval.
    /// </summary>
    [HttpPost("sire/import/trigger")]
    [Authorize(Policy = "Debug")]
    public async Task<IActionResult> TriggerSireImport(
        [FromServices] IServiceProvider services,
        CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        var job = ActivatorUtilities.CreateInstance<SireImportJob>(scope.ServiceProvider);

        try
        {
            await job.RunOnceAsync(cancellationToken);
            return Ok(new { status = "completed", message = "SireImportJob ran one cycle." });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = ex.GetType().Name, message = ex.Message });
        }
    }
}
