using CozyNest.Application.RealEstate;

namespace CozyNest.Application.Agent;

public sealed record AgUiSharedStateItem(
    string Mode,
    PropertyFilterQuery Filters,
    IReadOnlyList<PropertyResponseDto> Listings,
    IReadOnlyList<string> FavoriteIds,
    IReadOnlyList<string> RejectedIds,
    string? SelectedPropertyId,
    IReadOnlyList<string> ComparisonIds,
    string ActiveView,
    IReadOnlyList<QuickChipItem> QuickChips,
    PropertyAnalysisResponseDto? ActiveAnalysis,
    PropertyComparisonResponseDto? ActiveComparison,
    string? HighlightedRedFlagPropertyId);
