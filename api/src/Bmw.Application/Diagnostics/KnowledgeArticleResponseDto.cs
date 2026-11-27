namespace Bmw.Application.Diagnostics;

public sealed record KnowledgeArticleResponseDto(
    string Id,
    string Title,
    string ReleaseNoteRef,
    IReadOnlyList<string> AffectedOs,
    IReadOnlyList<string> AffectedCountries,
    string Category,
    string RootCause,
    IReadOnlyList<string> ResolutionSteps,
    bool RequiresDealerVisit);
