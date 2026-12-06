namespace CozyNest.Application.Agent;

public sealed record ImageVisualMatch(
    string PropertyId,
    string MatchedImageUrl,
    string MatchedRoomType,
    int SimilarityPercent,
    bool IsExactMatch);

public sealed record ImageVisualSearchResult(
    string? ExtractedVisualProfile,
    IReadOnlyList<ImageVisualMatch> Matches);

public interface IPropertyImageMatcher
{
    Task<ImageVisualSearchResult> RankEligiblePropertiesAsync(
        string? imageDataUrl,
        IReadOnlyCollection<string> eligiblePropertyIds,
        CancellationToken cancellationToken = default);
}

