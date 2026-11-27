using System.Text.Json;

using Bmw.Domain.Diagnostics;

namespace Bmw.Application.Diagnostics;

internal sealed class BmwMcpToolbox(
    ICarDataDatasetProvider vehicleProvider,
    IKnowledgeBaseProvider knowledgeBaseProvider) : IBmwMcpToolbox
{
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public CarDataVehicleProfile? FindVehicleCarData(string vehicleId)
    {
        string normalized = (vehicleId ?? string.Empty).Trim();

        if (normalized.Length == 0)
        {
            return null;
        }

        IReadOnlyList<CarDataVehicleProfile> vehicles = vehicleProvider.GetVehicles();

        return vehicles.FirstOrDefault(v =>
            v.Id.Equals(normalized, StringComparison.OrdinalIgnoreCase)
            || v.Model.Contains(normalized, StringComparison.OrdinalIgnoreCase));
    }

    public CarDataVehicleProfile GetVehicleCarData(string vehicleId)
    {
        IReadOnlyList<CarDataVehicleProfile> vehicles = vehicleProvider.GetVehicles();

        return FindVehicleCarData(vehicleId) ?? vehicles[0];
    }

    public KnowledgeBaseArticle SearchReleaseNotesAndFaq(string symptom, string osVersion, string country)
    {
        IReadOnlyList<KnowledgeBaseArticle> articles = knowledgeBaseProvider.GetArticles();
        string query = $"{symptom} {osVersion} {country}";

        KnowledgeBaseArticle? bestMatch = articles
            .Select(article => (Article: article, Score: ScoreArticle(article, query, osVersion, country)))
            .OrderByDescending(entry => entry.Score)
            .Select(entry => entry.Article)
            .FirstOrDefault();

        return bestMatch ?? articles[0];
    }

    public RegionalBackendStatus CheckBackendAndRegionalStatus(string country, string originMarket)
    {
        string normCountry = string.IsNullOrWhiteSpace(country) ? "RO" : country.Trim().ToUpperInvariant();
        string normOrigin = string.IsNullOrWhiteSpace(originMarket) ? "EU" : originMarket.Trim().ToUpperInvariant();

        if (string.Equals(normOrigin, "US", StringComparison.Ordinal)
            && string.Equals(normCountry, "RO", StringComparison.Ordinal))
        {
            return new RegionalBackendStatus(
                Country: normCountry,
                OriginMarket: normOrigin,
                ConnectedDriveServerStatus: "RESTRICTED_REGIONAL_ESIM",
                ESimRoamingStatus: "INACTIVE (Modul TCB/RAM US AT&T fara roaming in Europa)",
                RemoteCommandLatency: "N/A - Conexiune celulara indisponibila in RO",
                DiagnosticNote: "Vehiculele importate din SUA nu au acord de roaming eSIM pe retelele din Romania.");
        }

        if (string.Equals(normCountry, "RO", StringComparison.Ordinal))
        {
            return new RegionalBackendStatus(
                Country: normCountry,
                OriginMarket: normOrigin,
                ConnectedDriveServerStatus: "OPERATIONAL_WITH_ROAMING_DELAY",
                ESimRoamingStatus: "ACTIVE (Vodafone NL European Roaming)",
                RemoteCommandLatency: "40-90s delay posibil la wakeup SMS ('sending to vehicle')",
                DiagnosticNote: "Nodul regional EU-Central functioneaza; conexiunea prin eSIM Vodafone NL este activa.");
        }

        return new RegionalBackendStatus(
            Country: normCountry,
            OriginMarket: normOrigin,
            ConnectedDriveServerStatus: "OPTIMAL",
            ESimRoamingStatus: "ACTIVE (Native Deutsche Telekom eSIM)",
            RemoteCommandLatency: "< 5s (Raspuns nominal)",
            DiagnosticNote: "Toate serviciile regionale BMW ConnectedDrive si CarData REST API sunt operationale.");
    }

    public DealerTicketItem GenerateDealerTicket(string vehicleId, string diagnosisSummary)
    {
        CarDataVehicleProfile vehicle = GetVehicleCarData(vehicleId);
        KnowledgeBaseArticle article = SearchReleaseNotesAndFaq(diagnosisSummary, vehicle.OsVersion, vehicle.Country);

        string ticketSuffix = vehicle.Id switch
        {
            "bmw-i4-edrive40" => "0326-I4",
            "bmw-x5-g05-us" => "US-ROAM",
            _ => "0726-X3",
        };

        string payload = JsonSerializer.Serialize(new
        {
            carDataSyncAgeHours = vehicle.LastSyncHoursAgo,
            iDrivePrivacyAllServices = vehicle.IDriveDataPrivacyAllServices,
            euDataActQuota = $"{vehicle.CarDataQuotaUsed}/{vehicle.CarDataQuotaLimit} calls (24h)",
            osBuild = vehicle.OsVersion,
            appVersion = vehicle.AppVersion ?? "6.5",
            pendingOtaGhost = vehicle.PendingOtaGhost,
            eSimProvider = vehicle.ESimProvider ?? "Vodafone NL",
            roamingActive = vehicle.RoamingActiveInEu,
            kbMatched = article.Id,
            requiresWorkshopVisit = article.RequiresDealerVisit,
        }, _jsonOptions);

        return new DealerTicketItem(
            TicketId: $"BMW-CD-2026-{ticketSuffix}",
            VinModel: $"{vehicle.Model} (VIN: {vehicle.VinMasked})",
            RootCauseCategory: article.Category,
            TechnicalPayload: payload);
    }

    private static int ScoreArticle(KnowledgeBaseArticle article, string query, string osVersion, string country)
    {
        int score = 0;

        foreach (string kw in article.Keywords)
        {
            if (query.Contains(kw, StringComparison.OrdinalIgnoreCase))
            {
                score += 3;
            }
        }

        if (!string.IsNullOrWhiteSpace(osVersion)
            && article.AffectedOs.Any(os => osVersion.Contains(os, StringComparison.OrdinalIgnoreCase)))
        {
            score += 2;
        }

        if (!string.IsNullOrWhiteSpace(country)
            && (article.AffectedCountries.Contains("ALL", StringComparer.OrdinalIgnoreCase)
                || article.AffectedCountries.Contains(country, StringComparer.OrdinalIgnoreCase)))
        {
            score += 1;
        }

        return score;
    }
}
