using Bmw.Application.Diagnostics;
using Bmw.Domain.Diagnostics;

namespace Bmw.Infrastructure.Datasets;

internal sealed class JsonKnowledgeBaseProvider : IKnowledgeBaseProvider
{
    private readonly IReadOnlyList<KnowledgeBaseArticle> _articles;

    public JsonKnowledgeBaseProvider()
    {
        List<KnowledgeArticleRecord>? loaded = JsonDatasetLoader.Load<List<KnowledgeArticleRecord>>("bmw-knowledge-base.json");
        _articles = loaded is { Count: > 0 }
            ? [.. loaded.Select(ToDomain)]
            : GetDefaultKnowledgeBase();
    }

    public IReadOnlyList<KnowledgeBaseArticle> GetArticles() => _articles;

    private static KnowledgeBaseArticle ToDomain(KnowledgeArticleRecord record) =>
        new(
            record.Id,
            record.Title,
            record.ReleaseNoteRef,
            record.AffectedOs,
            record.AffectedCountries,
            record.Keywords,
            record.Category,
            record.RootCause,
            record.ResolutionSteps,
            record.RequiresDealerVisit);

    private static IReadOnlyList<KnowledgeBaseArticle> GetDefaultKnowledgeBase() =>
    [
        new KnowledgeBaseArticle(
            "KB-PRIVACY-3DVIEW",
            "Remote 3D View și My Trips blocate / Status vehicul neactualizat",
            "FAQ-CD-2026-01",
            ["OS 8", "OS 8.5", "OS 9"],
            ["RO", "DE", "ALL"],
            ["remote 3d view", "3d view", "my trips", "status", "actualizeaza", "74", "data privacy", "privacy", "all services", "x3", "g45"],
            "IDRIVE_PRIVACY_CONSENT_DISABLED",
            "Opțiunea 'Data Privacy -> All services' este dezactivată în meniul iDrive, blocând sincronizarea CarData și camerele Remote 3D View.",
            [
                "În vehicul, deschide meniul iDrive: Settings -> Data Privacy.",
                "Selectează 'All services including analysis' și activează Remote 3D View & My Trips.",
                "Trage în jos (pull-to-refresh) în aplicația My BMW cu motorul pornit.",
            ],
            false),
    ];

    private sealed record KnowledgeArticleRecord(
        string Id,
        string Title,
        string ReleaseNoteRef,
        List<string> AffectedOs,
        List<string> AffectedCountries,
        List<string> Keywords,
        string Category,
        string RootCause,
        List<string> ResolutionSteps,
        bool RequiresDealerVisit);
}
