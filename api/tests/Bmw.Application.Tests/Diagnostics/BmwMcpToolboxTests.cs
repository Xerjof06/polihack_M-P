using Bmw.Application.Diagnostics;
using Bmw.Domain.Diagnostics;

using Microsoft.Extensions.DependencyInjection;

namespace Bmw.Application.Tests.Diagnostics;

public sealed class BmwMcpToolboxTests
{
    private static IBmwMcpToolbox CreateToolbox()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddSingleton<ICarDataDatasetProvider, StubCarDataProvider>();
        services.AddSingleton<IKnowledgeBaseProvider, StubKnowledgeProvider>();

        using ServiceProvider provider = services.BuildServiceProvider();

        return provider.GetRequiredService<IBmwMcpToolbox>();
    }

    [Fact]
    public void CheckBackendAndRegionalStatusFlagsUsImportsInRo()
    {
        IBmwMcpToolbox toolbox = CreateToolbox();

        RegionalBackendStatus status = toolbox.CheckBackendAndRegionalStatus("RO", "US");

        Assert.Equal("RESTRICTED_REGIONAL_ESIM", status.ConnectedDriveServerStatus);
    }

    [Fact]
    public void SearchReleaseNotesMatchesKeywordsAndOs()
    {
        IBmwMcpToolbox toolbox = CreateToolbox();

        KnowledgeBaseArticle match = toolbox.SearchReleaseNotesAndFaq("Hey Alexa nu merge", "OS 9", "RO");

        Assert.Equal("KB-ALEXA-OS9-0726", match.Id);
    }

    [Fact]
    public void GenerateDealerTicketFormatsTicketIdAndCategory()
    {
        IBmwMcpToolbox toolbox = CreateToolbox();

        DealerTicketItem ticket = toolbox.GenerateDealerTicket("bmw-i4-edrive40", "Remote Parking 03/2026.30");

        Assert.Equal("BMW-CD-2026-0326-I4", ticket.TicketId);
        Assert.Equal("APP_VERSION_MISMATCH_03_26", ticket.RootCauseCategory);
    }

    private sealed class StubCarDataProvider : ICarDataDatasetProvider
    {
        public IReadOnlyList<CarDataVehicleProfile> GetVehicles() =>
        [
            new CarDataVehicleProfile(
                "bmw-x3-g45",
                "WBA55GP090N128491",
                "BMW X3 G45 (2025)",
                "OS 9 (07/2026.20)",
                "RO",
                "EU",
                74,
                false,
                12,
                50,
                "Vodafone NL",
                true,
                "6.5",
                null,
                46.7712,
                23.6236,
                "Cluj-Napoca, RO"),
            new CarDataVehicleProfile(
                "bmw-i4-edrive40",
                "WBY73AW050FP84920",
                "BMW i4 eDrive40 (2025)",
                "OS 8.5 (03/2026.30)",
                "DE",
                "EU",
                1,
                true,
                8,
                50,
                "Deutsche Telekom",
                true,
                "6.4",
                "11/2025.50",
                48.177,
                11.556,
                "München, DE"),
        ];
    }

    private sealed class StubKnowledgeProvider : IKnowledgeBaseProvider
    {
        public IReadOnlyList<KnowledgeBaseArticle> GetArticles() =>
        [
            new KnowledgeBaseArticle(
                "KB-ALEXA-OS9-0726",
                "Alexa deprecated",
                "RN-07/2026.20-OS9",
                ["OS 9"],
                ["RO"],
                ["alexa"],
                "RELEASE_NOTES_07_26_DEPRECATION",
                "Alexa classic removed",
                ["Use IPA in English"],
                false),
            new KnowledgeBaseArticle(
                "KB-REMOTEPARK-0326",
                "Remote Parking mismatch",
                "RN-03/2026.30-APP65",
                ["OS 8.5"],
                ["DE"],
                ["remote parking", "03/2026.30"],
                "APP_VERSION_MISMATCH_03_26",
                "Requires My BMW 6.5+",
                ["Update My BMW App"],
                false),
        ];
    }
}
