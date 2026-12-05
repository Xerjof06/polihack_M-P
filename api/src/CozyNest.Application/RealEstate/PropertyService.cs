using System.Globalization;
using System.Text;

using CozyNest.Application.Errors;
using CozyNest.Domain.RealEstate;

namespace CozyNest.Application.RealEstate;

internal sealed class PropertyService(
    IPropertyRepository propertyRepository,
    INeighborhoodRepository neighborhoodRepository,
    IFairPriceService fairPriceService,
    ITrueCostService trueCostService) : IPropertyService
{
    private const decimal RentScaleMaxPriceThreshold = 5000m;

    public async Task<IReadOnlyList<PropertyResponseDto>> Search(
        PropertyFilterQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        IReadOnlyList<PropertyListing> properties = await propertyRepository.GetAllAsync(cancellationToken);
        IReadOnlyList<Neighborhood> neighborhoods = await neighborhoodRepository.GetAllAsync(cancellationToken);
        Dictionary<string, Neighborhood> neighborhoodById = neighborhoods.ToDictionary(n => n.Id, StringComparer.OrdinalIgnoreCase);

        IEnumerable<PropertyListing> filtered = properties;
        bool isAllMode = string.IsNullOrWhiteSpace(query.Mode)
            || string.Equals(query.Mode, ListingModes.All, StringComparison.OrdinalIgnoreCase);

        if (!isAllMode)
        {
            filtered = filtered.Where(p => string.Equals(p.Mode, query.Mode, StringComparison.OrdinalIgnoreCase));
        }

        // Guard against a leftover rent-scale maxPrice hiding buy listings when mode is 'all'.
        if (query.MaxPrice is > 0 && (!isAllMode || query.MaxPrice.Value > RentScaleMaxPriceThreshold))
        {
            filtered = filtered.Where(p => p.Price <= query.MaxPrice.Value);
        }

        if (query.MinPrice is > 0)
        {
            filtered = filtered.Where(p => p.Price >= query.MinPrice.Value);
        }

        if (query.MinSqm is > 0)
        {
            filtered = filtered.Where(p => p.Sqm >= query.MinSqm.Value);
        }

        if (query.Rooms is > 0)
        {
            filtered = query.Rooms.Value == 3
                ? filtered.Where(p => p.Rooms >= 3)
                : filtered.Where(p => p.Rooms == query.Rooms.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.NeighborhoodId))
        {
            filtered = filtered.Where(p => string.Equals(p.NeighborhoodId, query.NeighborhoodId, StringComparison.OrdinalIgnoreCase));
        }

        if (query.PetFriendly)
        {
            filtered = filtered.Where(p => p.PetFriendly);
        }

        if (query.CentralHeatingOnly)
        {
            filtered = filtered.Where(p => string.Equals(p.HeatingType, HeatingTypes.CentralOwn, StringComparison.Ordinal));
        }

        if (query.WorkFromHomeReady)
        {
            filtered = filtered.Where(p => p.WorkFromHomeReady);
        }

        if (query.BathroomWindowOnly)
        {
            filtered = filtered.Where(HasBathroomWindow);
        }

        if (query.HasElevatorOnly)
        {
            filtered = filtered.Where(p => p.HasElevator);
        }

        if (query.ExcludeGroundFloor)
        {
            filtered = filtered.Where(p => p.Floor > 0);
        }

        if (query.ExcludeRedFlags)
        {
            filtered = filtered.Where(p => p.RedFlags.Count == 0);
        }

        if (query.ExcludeIds is { Count: > 0 })
        {
            HashSet<string> excluded = query.ExcludeIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
            filtered = filtered.Where(p => !excluded.Contains(p.Id));
        }

        if (query.VibeTags is { Count: > 0 })
        {
            if (query.VibeTags.Any(tag => string.Equals(tag, "cozy", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "bright", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "modern", StringComparison.OrdinalIgnoreCase)
                || string.Equals(tag, "scandinavian", StringComparison.OrdinalIgnoreCase)))
            {
                filtered = filtered.Where(p => !p.VibeTags.Any(t => string.Equals(t, "outdated-furniture", StringComparison.OrdinalIgnoreCase)));
            }

            filtered = filtered.Where(p => query.VibeTags.Any(req =>
                p.VibeTags.Any(tag => string.Equals(tag, req, StringComparison.OrdinalIgnoreCase))));
        }

        if (!string.IsNullOrWhiteSpace(query.SearchQuery))
        {
            string term = NormalizeForSearch(query.SearchQuery);
            HashSet<string> knownCities = neighborhoods
                .Select(n => NormalizeForSearch(n.City))
                .Where(city => city.Length > 0)
                .ToHashSet(StringComparer.Ordinal);

            bool matchesKnownCity = knownCities.Any(city =>
                city.Equals(term, StringComparison.Ordinal)
                || (term.Length >= 4 && city.StartsWith(term, StringComparison.Ordinal)));

            if (matchesKnownCity)
            {
                filtered = filtered.Where(p =>
                    neighborhoodById.TryGetValue(p.NeighborhoodId, out Neighborhood? nb)
                    && NormalizeForSearch(nb.City).Contains(term, StringComparison.Ordinal));
            }
            else if (IsPositiveBathroomWindowQuery(term))
            {
                filtered = filtered.Where(HasBathroomWindow);
            }
            else
            {
                filtered = filtered.Where(p =>
                    NormalizeForSearch(p.Title).Contains(term, StringComparison.Ordinal)
                    || NormalizeForSearch(p.Description).Contains(term, StringComparison.Ordinal)
                    || NormalizeForSearch(p.Address).Contains(term, StringComparison.Ordinal)
                    || p.VibeTags.Any(tag => NormalizeForSearch(tag).Contains(term, StringComparison.Ordinal))
                    || (neighborhoodById.TryGetValue(p.NeighborhoodId, out Neighborhood? nb)
                        && (NormalizeForSearch(nb.Name).Contains(term, StringComparison.Ordinal)
                            || NormalizeForSearch(nb.City).Contains(term, StringComparison.Ordinal))));
            }
        }

        List<PropertyResponseDto> results = [];

        foreach (PropertyListing property in filtered)
        {
            if (!neighborhoodById.TryGetValue(property.NeighborhoodId, out Neighborhood? neighborhood))
            {
                continue;
            }

            FairPriceAnalysisDto fairPrice = fairPriceService.Analyze(property, neighborhood);
            results.Add(RealEstateMapper.ToDto(property, neighborhood, fairPrice, query.VibeTags));
        }

        IEnumerable<PropertyResponseDto> ordered = NormalizeSortBy(query.SortBy) switch
        {
            "price_asc" => results.OrderBy(item => item.Price).ThenBy(item => item.DeltaPercent),
            "price_desc" => results.OrderByDescending(item => item.Price).ThenBy(item => item.DeltaPercent),
            "sqm_desc" => results.OrderByDescending(item => item.Sqm).ThenBy(item => item.Price),
            _ => results.OrderByDescending(item => item.VibeMatchPercent).ThenBy(item => item.DeltaPercent),
        };

        if (query.Limit is > 0)
        {
            ordered = ordered.Take(query.Limit.Value);
        }

        return [.. ordered];
    }

    public async Task<Outcome<PropertyResponseDto>> GetById(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return new(new Refusal(ErrorCode.PropertyNotFound));
        }

        PropertyListing? property = await propertyRepository.GetByIdAsync(id, cancellationToken);

        if (property is null)
        {
            return new(new Refusal(ErrorCode.PropertyNotFound));
        }

        Neighborhood? neighborhood = await neighborhoodRepository.GetByIdAsync(property.NeighborhoodId, cancellationToken);

        if (neighborhood is null)
        {
            return new(new Refusal(ErrorCode.NeighborhoodNotFound));
        }

        FairPriceAnalysisDto fairPrice = fairPriceService.Analyze(property, neighborhood);

        return new(RealEstateMapper.ToDto(property, neighborhood, fairPrice));
    }

    public async Task<Outcome<PropertyAnalysisResponseDto>> GetAnalysis(
        string id,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return new(new Refusal(ErrorCode.PropertyNotFound));
        }

        PropertyListing? property = await propertyRepository.GetByIdAsync(id, cancellationToken);

        if (property is null)
        {
            return new(new Refusal(ErrorCode.PropertyNotFound));
        }

        Neighborhood? neighborhood = await neighborhoodRepository.GetByIdAsync(property.NeighborhoodId, cancellationToken);

        if (neighborhood is null)
        {
            return new(new Refusal(ErrorCode.NeighborhoodNotFound));
        }

        FairPriceAnalysisDto fairPrice = fairPriceService.Analyze(property, neighborhood);
        TrueCostBreakdownDto trueCost = trueCostService.Calculate(property, neighborhood);

        return new(new PropertyAnalysisResponseDto(
            Property: RealEstateMapper.ToDto(property, neighborhood, fairPrice),
            Neighborhood: RealEstateMapper.ToDto(neighborhood),
            FairPrice: fairPrice,
            TrueCost: trueCost));
    }

    public async Task<Outcome<PropertyComparisonResponseDto>> Compare(
        PropertyCompareRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        List<string> uniqueIds = [.. request.PropertyIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.OrdinalIgnoreCase)];

        if (uniqueIds.Count is < 2 or > 3)
        {
            return new(new Refusal(
                ErrorCode.InvalidComparisonCount,
                [new FieldError(nameof(PropertyCompareRequestDto.PropertyIds), ErrorCode.InvalidComparisonCount)]));
        }

        List<PropertyComparisonItem> items = [];

        foreach (string id in uniqueIds)
        {
            Outcome<PropertyAnalysisResponseDto> outcome = await GetAnalysis(id, cancellationToken);

            if (outcome.Refusal is not null)
            {
                return new(outcome.Refusal);
            }

            PropertyAnalysisResponseDto analysis = outcome.Value;
            items.Add(new PropertyComparisonItem(
                Property: analysis.Property,
                Neighborhood: analysis.Neighborhood,
                FairPrice: analysis.FairPrice,
                TrueCost: analysis.TrueCost));
        }

        PropertyComparisonItem bestValue = items.OrderBy(i => i.FairPrice.DeltaPercent).First();
        PropertyComparisonItem lowestCost = items.OrderBy(i =>
            string.Equals(i.Property.Mode, ListingModes.Rent, StringComparison.Ordinal)
                ? i.TrueCost.TotalMonthlyRentCost
                : i.TrueCost.UpfrontMoveInCost).First();
        PropertyComparisonItem coziest = items.OrderByDescending(i => i.Property.CozyScore)
            .ThenByDescending(i => i.Property.NaturalLightScore)
            .First();

        string summary =
            $"Cel mai bun raport preț/piață: {bestValue.Property.Title} ({bestValue.FairPrice.DeltaPercent:+0.0;-0.0;0}%). " +
            $"Cel mai cozy: {coziest.Property.Title} ({coziest.Property.CozyScore}/10).";

        return new(new PropertyComparisonResponseDto(
            Items: items,
            BestValuePropertyId: bestValue.Property.Id,
            LowestTrueCostPropertyId: lowestCost.Property.Id,
            CoziestPropertyId: coziest.Property.Id,
            Summary: summary));
    }

    private static string NormalizeSortBy(string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return "relevance";
        }

        return sortBy.Trim().ToLowerInvariant() switch
        {
            "price_asc" or "asc" or "cheapest" or "price" => "price_asc",
            "price_desc" or "desc" or "most_expensive" => "price_desc",
            "sqm_desc" or "largest" => "sqm_desc",
            _ => "relevance",
        };
    }

    private static bool HasBathroomWindow(PropertyListing property)
    {
        string description = NormalizeForSearch(property.Description);

        if (description.Contains("fara geam", StringComparison.Ordinal)
            || description.Contains("nu are geam", StringComparison.Ordinal))
        {
            return false;
        }

        return description.Contains("geam la baie", StringComparison.Ordinal)
            || description.Contains("baie cu geam", StringComparison.Ordinal)
            || description.Contains("aerisire naturala la baie", StringComparison.Ordinal);
    }

    private static bool IsPositiveBathroomWindowQuery(string normalizedTerm) =>
        normalizedTerm.Contains("geam", StringComparison.Ordinal)
        && normalizedTerm.Contains("baie", StringComparison.Ordinal)
        && !normalizedTerm.Contains("fara", StringComparison.Ordinal);

    private static string NormalizeForSearch(string value)
    {
        string trimmed = value.Trim();

        if (trimmed.Length == 0)
        {
            return string.Empty;
        }

        string decomposed = trimmed.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);

        foreach (char ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(char.ToLowerInvariant(ch));
            }
        }

        return builder.ToString();
    }
}
