using CozyNest.Api.Caching;
using CozyNest.Api.Errors;
using CozyNest.Application.Errors;
using CozyNest.Application.RealEstate;

using Microsoft.AspNetCore.Mvc;

namespace CozyNest.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class PropertiesController(IPropertyService propertyService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<PropertyResponseDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PropertyResponseDto>>> Get(
        [FromQuery] string? mode,
        [FromQuery] decimal? maxPrice,
        [FromQuery] int? minSqm,
        [FromQuery] int? rooms,
        [FromQuery] string? neighborhoodId,
        [FromQuery] string[]? vibeTags,
        [FromQuery] bool petFriendly,
        [FromQuery] bool centralHeatingOnly,
        [FromQuery] bool workFromHomeReady,
        [FromQuery] string[]? excludeIds,
        [FromQuery] string? searchQuery,
        [FromQuery] bool bathroomWindowOnly,
        [FromQuery] int? limit,
        [FromQuery] string? sortBy,
        [FromQuery] decimal? minPrice,
        [FromQuery] bool hasElevatorOnly,
        [FromQuery] bool excludeGroundFloor,
        [FromQuery] bool excludeRedFlags,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> normalizedVibes = SplitCommaValues(vibeTags);
        IReadOnlyList<string> normalizedExcludes = SplitCommaValues(excludeIds);

        var query = new PropertyFilterQuery(
            Mode: mode,
            MaxPrice: maxPrice,
            MinSqm: minSqm,
            Rooms: rooms,
            NeighborhoodId: neighborhoodId,
            VibeTags: normalizedVibes,
            PetFriendly: petFriendly,
            CentralHeatingOnly: centralHeatingOnly,
            WorkFromHomeReady: workFromHomeReady,
            ExcludeIds: normalizedExcludes,
            SearchQuery: searchQuery,
            BathroomWindowOnly: bathroomWindowOnly,
            Limit: limit,
            SortBy: sortBy,
            MinPrice: minPrice,
            HasElevatorOnly: hasElevatorOnly,
            ExcludeGroundFloor: excludeGroundFloor,
            ExcludeRedFlags: excludeRedFlags);

        IReadOnlyList<PropertyResponseDto> results = await propertyService.Search(query, cancellationToken);

        return Ok(results);
    }

    [HttpGet("{id}")]
    [ProducesResponseType<PropertyResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<PropertyResponseDto>> GetById(string id, CancellationToken cancellationToken)
    {
        Outcome<PropertyResponseDto> outcome = await propertyService.GetById(id, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }

    [HttpGet("{id}/analysis")]
    [ProducesResponseType<PropertyAnalysisResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<PropertyAnalysisResponseDto>> GetAnalysis(string id, CancellationToken cancellationToken)
    {
        Outcome<PropertyAnalysisResponseDto> outcome = await propertyService.GetAnalysis(id, cancellationToken);

        if (outcome.Refusal is not null)
        {
            return OutcomeResults.Ok(outcome);
        }

        string entityTag = EntityTag.Compute(outcome.Value);
        Response.Headers.ETag = entityTag;

        return Request.MatchesEntityTag(entityTag)
            ? StatusCode(StatusCodes.Status304NotModified)
            : Ok(outcome.Value);
    }

    [HttpPost("compare")]
    [ProducesResponseType<PropertyComparisonResponseDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, RefusalResults.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity, RefusalResults.ContentType)]
    public async Task<ActionResult<PropertyComparisonResponseDto>> Compare(
        [FromBody] PropertyCompareRequestDto request,
        CancellationToken cancellationToken)
    {
        Outcome<PropertyComparisonResponseDto> outcome = await propertyService.Compare(request, cancellationToken);

        return OutcomeResults.Ok(outcome);
    }

    private static IReadOnlyList<string> SplitCommaValues(string[]? values)
    {
        if (values is null || values.Length == 0)
        {
            return [];
        }

        return
        [
            .. values
                .SelectMany(v => v.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Where(v => !string.IsNullOrWhiteSpace(v))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }
}
