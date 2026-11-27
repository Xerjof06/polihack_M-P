using Bmw.Api.Errors;
using Bmw.Application.Diagnostics;
using Bmw.Application.Errors;

using Microsoft.AspNetCore.Mvc;

namespace Bmw.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AiController(IDiagnosticsService diagnosticsService) : ControllerBase
{
    [HttpPost("analyze")]
    [ProducesResponseType<AiAnalysisResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, RefusalResults.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<AiAnalysisResponseDto>> Analyze(
        [FromBody] AiAnalysisRequestDto request,
        CancellationToken cancellationToken)
    {
        Outcome<AiAnalysisResponseDto> outcome = await diagnosticsService.AnalyzeScenario(request, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }
}
