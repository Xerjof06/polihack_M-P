using CozyNest.Api.Caching;
using CozyNest.Api.Errors;
using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class NeighborhoodsController(INeighborhoodService neighborhoodService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<NeighborhoodResponseDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    public async Task<ActionResult<IReadOnlyList<NeighborhoodResponseDto>>> Get(CancellationToken cancellationToken)
    {
        IReadOnlyList<NeighborhoodResponseDto> neighborhoods = await neighborhoodService.GetAll(cancellationToken);
        string entityTag = EntityTag.Compute(neighborhoods);
        Response.Headers.ETag = entityTag;

        return Request.MatchesEntityTag(entityTag)
            ? StatusCode(StatusCodes.Status304NotModified)
            : Ok(neighborhoods);
    }

    [HttpGet("{id}")]
    [ProducesResponseType<NeighborhoodResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<NeighborhoodResponseDto>> GetById(string id, CancellationToken cancellationToken)
    {
        Outcome<NeighborhoodResponseDto> outcome = await neighborhoodService.GetById(id, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }
}
