using CozyNest.Api.Errors;
using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ViewingsController(
    IViewingService viewingService,
    IHostEnvironment hostEnvironment) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<ViewingRequestResponseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ViewingRequestResponseDto>>> Get(CancellationToken cancellationToken)
    {
        IReadOnlyList<ViewingRequestResponseDto> viewings = await viewingService.GetAll(cancellationToken);

        return Ok(viewings);
    }

    [HttpPost]
    [ProducesResponseType<ViewingRequestResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, RefusalResults.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<ViewingRequestResponseDto>> Post(
        [FromBody] CreateViewingRequestDto request,
        CancellationToken cancellationToken)
    {
        Outcome<ViewingRequestResponseDto> outcome = await viewingService.Create(request, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(CancellationToken cancellationToken)
    {
        if (!hostEnvironment.IsDevelopment())
        {
            return NotFound();
        }

        await viewingService.ResetAll(cancellationToken);

        return NoContent();
    }
}
