namespace Bmw.Domain.Diagnostics;

public sealed class KnowledgeBaseArticle
{
    public string Id { get; private set; }

    public string Title { get; private set; }

    public string ReleaseNoteRef { get; private set; }

    public IReadOnlyList<string> AffectedOs { get; private set; }

    public IReadOnlyList<string> AffectedCountries { get; private set; }

    public IReadOnlyList<string> Keywords { get; private set; }

    public string Category { get; private set; }

    public string RootCause { get; private set; }

    public IReadOnlyList<string> ResolutionSteps { get; private set; }

    public bool RequiresDealerVisit { get; private set; }

    public KnowledgeBaseArticle(
        string id,
        string title,
        string releaseNoteRef,
        IReadOnlyList<string> affectedOs,
        IReadOnlyList<string> affectedCountries,
        IReadOnlyList<string> keywords,
        string category,
        string rootCause,
        IReadOnlyList<string> resolutionSteps,
        bool requiresDealerVisit)
    {
        Validate(
            id,
            title,
            releaseNoteRef,
            affectedOs,
            affectedCountries,
            keywords,
            category,
            rootCause,
            resolutionSteps);

        Id = id;
        Title = title;
        ReleaseNoteRef = releaseNoteRef;
        AffectedOs = [.. affectedOs];
        AffectedCountries = [.. affectedCountries];
        Keywords = [.. keywords];
        Category = category;
        RootCause = rootCause;
        ResolutionSteps = [.. resolutionSteps];
        RequiresDealerVisit = requiresDealerVisit;
    }

    private static void Validate(
        string id,
        string title,
        string releaseNoteRef,
        IReadOnlyList<string> affectedOs,
        IReadOnlyList<string> affectedCountries,
        IReadOnlyList<string> keywords,
        string category,
        string rootCause,
        IReadOnlyList<string> resolutionSteps)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentException.ThrowIfNullOrWhiteSpace(releaseNoteRef);
        ArgumentNullException.ThrowIfNull(affectedOs);
        ArgumentNullException.ThrowIfNull(affectedCountries);
        ArgumentNullException.ThrowIfNull(keywords);
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentException.ThrowIfNullOrWhiteSpace(rootCause);
        ArgumentNullException.ThrowIfNull(resolutionSteps);

        if (resolutionSteps.Count == 0)
        {
            throw new ArgumentException("At least one resolution step is required.", nameof(resolutionSteps));
        }
    }
}
