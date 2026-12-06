using CozyNest.Api.Errors;
using CozyNest.Application.Errors;
using CozyNest.Application.Leads;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class LeadsController(ILeadService leadService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PreQualifiedLeadResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<IReadOnlyList<PreQualifiedLeadResponseDto>>> GetAll(
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        Outcome<IReadOnlyList<PreQualifiedLeadResponseDto>> outcome = await leadService.GetAll(status, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }

    [HttpPost]
    [ProducesResponseType<PreQualifiedLeadResponseDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, RefusalResults.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<PreQualifiedLeadResponseDto>> Create(
        [FromBody] CreateLeadRequestDto request,
        CancellationToken cancellationToken)
    {
        Outcome<PreQualifiedLeadResponseDto> outcome = await leadService.Create(request, cancellationToken);

        if (outcome.Refusal is not null)
        {
            return OutcomeResults.Ok(outcome);
        }

        return Created($"/api/leads/{outcome.Value.Id}", outcome.Value);
    }

    [HttpPatch("{id}/status")]
    [ProducesResponseType<PreQualifiedLeadResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, RefusalResults.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<PreQualifiedLeadResponseDto>> UpdateStatus(
        string id,
        [FromBody] UpdateLeadStatusRequestDto request,
        CancellationToken cancellationToken)
    {
        Outcome<PreQualifiedLeadResponseDto> outcome = await leadService.UpdateStatus(id, request, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }
}
