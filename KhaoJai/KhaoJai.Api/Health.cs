using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace KhaoJai.Api;

public sealed class Health(HealthCheckService checks)
{
    [Function(nameof(Health))]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "health")] HttpRequest request)
    {
        var report = await checks.CheckHealthAsync(request.HttpContext.RequestAborted);
        return report.Status == HealthStatus.Healthy
            ? new OkObjectResult(new { status = "healthy" })
            : new StatusCodeResult(StatusCodes.Status503ServiceUnavailable);
    }
}
