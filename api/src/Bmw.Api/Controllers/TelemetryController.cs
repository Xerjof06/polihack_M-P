using Bmw.Api.Caching;
using Bmw.Application.Diagnostics;

using Microsoft.AspNetCore.Mvc;

namespace Bmw.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class TelemetryController(IDiagnosticsService diagnosticsService) : ControllerBase
{
    [HttpGet("vehicles")]
    [ProducesResponseType<IReadOnlyList<VehicleProfileResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public ActionResult<IReadOnlyList<VehicleProfileResponseDto>> GetVehicles() =>
        OkWithEntityTag(diagnosticsService.GetVehicles());

    [HttpGet("knowledge")]
    [ProducesResponseType<IReadOnlyList<KnowledgeArticleResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public ActionResult<IReadOnlyList<KnowledgeArticleResponseDto>> GetKnowledge() =>
        OkWithEntityTag(diagnosticsService.GetKnowledgeBase());

    private ActionResult<T> OkWithEntityTag<T>(T payload)
    {
        string entityTag = EntityTag.Compute(payload);
        Response.Headers.ETag = entityTag;

        return Request.MatchesEntityTag(entityTag)
            ? StatusCode(StatusCodes.Status304NotModified)
            : Ok(payload);
    }
}
