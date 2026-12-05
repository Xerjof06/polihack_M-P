using CozyNest.Application.Health;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController(IHealthService healthService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<HealthResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<HealthResponseDto>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponseDto>> Get(CancellationToken cancellationToken)
    {
        HealthResponseDto health = await healthService.GetHealth(cancellationToken);
        Response.Headers.CacheControl = "no-store";

        return health.Status == HealthStatuses.Healthy
            ? Ok(health)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, health);
    }
}
