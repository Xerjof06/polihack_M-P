using Bmw.Application.Errors;
using Bmw.Domain.Diagnostics;

using Microsoft.Extensions.Logging;

namespace Bmw.Application.Diagnostics;

internal sealed class DiagnosticsService(
    IBmwMcpToolbox toolbox,
    ICarDataDatasetProvider vehicleProvider,
    IKnowledgeBaseProvider knowledgeBaseProvider,
    IAiCompletionClient aiCompletionClient,
    ILogger<DiagnosticsService> logger) : IDiagnosticsService
{
    public async Task<Outcome<AiAnalysisResponseDto>> AnalyzeScenario(
        AiAnalysisRequestDto request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (!string.IsNullOrWhiteSpace(request.VehicleId)
            && toolbox.FindVehicleCarData(request.VehicleId) is null)
        {
            logger.UnknownVehicleRequested();

            return new(new Refusal(
                ErrorCode.VehicleNotFound,
                [new FieldError(nameof(AiAnalysisRequestDto.VehicleId), ErrorCode.VehicleNotFound)]));
        }

        string effectiveVehicleId = ResolveVehicleId(request);
        AiAnalysisRequestDto normalizedRequest = request with { VehicleId = effectiveVehicleId };

        AiAnalysisResponseDto? llmResponse = await aiCompletionClient.CompleteWithMcpToolsAsync(
            normalizedRequest,
            toolbox,
            cancellationToken);

        if (llmResponse is not null)
        {
            return new(llmResponse);
        }

        logger.RunningFallbackDiagnostics();

        return new(BuildFallbackResponse(normalizedRequest));
    }

    public IReadOnlyList<VehicleProfileResponseDto> GetVehicles() =>
        [.. vehicleProvider.GetVehicles().Select(vehicle => new VehicleProfileResponseDto(
            Id: vehicle.Id,
            VinMasked: vehicle.VinMasked,
            Model: vehicle.Model,
            OsVersion: vehicle.OsVersion,
            Country: vehicle.Country,
            OriginMarket: vehicle.OriginMarket,
            LastSyncHoursAgo: vehicle.LastSyncHoursAgo,
            IDriveDataPrivacyAllServices: vehicle.IDriveDataPrivacyAllServices,
            CarDataQuotaUsed: vehicle.CarDataQuotaUsed,
            CarDataQuotaLimit: vehicle.CarDataQuotaLimit,
            ESimProvider: vehicle.ESimProvider,
            RoamingActiveInEu: vehicle.RoamingActiveInEu,
            AppVersion: vehicle.AppVersion,
            PendingOtaGhost: vehicle.PendingOtaGhost,
            LastKnownLocation: vehicle.LastKnownLocation))];

    public IReadOnlyList<KnowledgeArticleResponseDto> GetKnowledgeBase() =>
        [.. knowledgeBaseProvider.GetArticles().Select(article => new KnowledgeArticleResponseDto(
            Id: article.Id,
            Title: article.Title,
            ReleaseNoteRef: article.ReleaseNoteRef,
            AffectedOs: article.AffectedOs,
            AffectedCountries: article.AffectedCountries,
            Category: article.Category,
            RootCause: article.RootCause,
            ResolutionSteps: article.ResolutionSteps,
            RequiresDealerVisit: article.RequiresDealerVisit))];

    private static string ResolveVehicleId(AiAnalysisRequestDto request)
    {
        if (!string.IsNullOrWhiteSpace(request.VehicleId))
        {
            return request.VehicleId.Trim();
        }

        string queryText = $"{request.ScenarioName} {request.SymptomInput}";

        if (queryText.Contains("i4", StringComparison.OrdinalIgnoreCase)
            || queryText.Contains("03/2026", StringComparison.OrdinalIgnoreCase)
            || queryText.Contains("parking", StringComparison.OrdinalIgnoreCase))
        {
            return "bmw-i4-edrive40";
        }

        if (queryText.Contains("x5", StringComparison.OrdinalIgnoreCase)
            || queryText.Contains("sua", StringComparison.OrdinalIgnoreCase)
            || queryText.Contains("us", StringComparison.OrdinalIgnoreCase))
        {
            return "bmw-x5-g05-us";
        }

        return "bmw-x3-g45";
    }

    private AiAnalysisResponseDto BuildFallbackResponse(AiAnalysisRequestDto request)
    {
        CarDataVehicleProfile vehicle = toolbox.GetVehicleCarData(request.VehicleId ?? string.Empty);
        string searchQuery = string.IsNullOrWhiteSpace(request.SymptomInput)
            ? request.ScenarioName ?? string.Empty
            : $"{request.ScenarioName} {request.SymptomInput}".Trim();

        KnowledgeBaseArticle kbArticle = toolbox.SearchReleaseNotesAndFaq(searchQuery, vehicle.OsVersion, vehicle.Country);
        RegionalBackendStatus regionalStatus = toolbox.CheckBackendAndRegionalStatus(vehicle.Country, vehicle.OriginMarket);
        DealerTicketItem ticket = toolbox.GenerateDealerTicket(vehicle.Id, searchQuery);

        IReadOnlyList<McpToolCallItem> mcpTraces = BuildMcpTraces(vehicle, kbArticle, regionalStatus, ticket);
        IReadOnlyList<AiActionItem> recommendedActions = BuildRecommendedActions(kbArticle);
        string riskLevel = ResolveRiskLevel(vehicle, kbArticle);

        return new AiAnalysisResponseDto(
            IsFallback: true,
            Summary: $"[Diagnoză MCP Connected Services Doctor] Pentru {vehicle.Model} ({vehicle.OsVersion}): {kbArticle.RootCause}",
            RiskOrEfficiencyLevel: riskLevel,
            RecommendedActions: recommendedActions,
            MapPoints: BuildMapPoints(vehicle, regionalStatus),
            McpToolsExecuted: mcpTraces,
            GeneratedTicket: ticket);
    }

    private static IReadOnlyList<McpToolCallItem> BuildMcpTraces(
        CarDataVehicleProfile vehicle,
        KnowledgeBaseArticle kbArticle,
        RegionalBackendStatus regionalStatus,
        DealerTicketItem ticket) =>
    [
        new(
            ToolName: McpToolNames.GetVehicleCarData,
            Arguments: $"{{\"vehicleId\": \"{vehicle.Id}\"}}",
            ResultSummary: $"{vehicle.Model} | {vehicle.OsVersion} | Ultimul sync: acum {vehicle.LastSyncHoursAgo}h | DataPrivacyAllServices: {vehicle.IDriveDataPrivacyAllServices} | Cotă EU Data Act: {vehicle.CarDataQuotaUsed}/{vehicle.CarDataQuotaLimit} apeluri (24h)"),
        new(
            ToolName: McpToolNames.SearchReleaseNotesAndFaq,
            Arguments: $"{{\"symptom\": \"{kbArticle.Id}\", \"osVersion\": \"{vehicle.OsVersion}\", \"country\": \"{vehicle.Country}\"}}",
            ResultSummary: $"Match [{kbArticle.ReleaseNoteRef}]: {kbArticle.Title} — {kbArticle.Category}"),
        new(
            ToolName: McpToolNames.CheckBackendAndRegionalStatus,
            Arguments: $"{{\"country\": \"{vehicle.Country}\", \"originMarket\": \"{vehicle.OriginMarket}\"}}",
            ResultSummary: $"Backend: {regionalStatus.ConnectedDriveServerStatus} | {regionalStatus.ESimRoamingStatus}"),
        new(
            ToolName: McpToolNames.GenerateDealerTicket,
            Arguments: $"{{\"vehicleId\": \"{vehicle.Id}\", \"diagnosisSummary\": \"{kbArticle.Category}\"}}",
            ResultSummary: $"Tichet {ticket.TicketId} pregătit (Vizită service necesară: {(kbArticle.RequiresDealerVisit ? "DA" : "NU - Rezolvare Self-Service")})"),
    ];

    private static IReadOnlyList<AiActionItem> BuildRecommendedActions(KnowledgeBaseArticle kbArticle) =>
    [
        .. kbArticle.ResolutionSteps.Select((step, idx) => new AiActionItem(
            Title: $"Pasul {idx + 1}: {(idx == 0 ? "Acțiune Primară în Vehicul / App" : idx == 1 ? "Configurare & Sincronizare" : "Verificare Finală")}",
            Description: step,
            Priority: idx == 0 ? ActionPriority.High : idx == 1 ? ActionPriority.Medium : ActionPriority.Low)),
    ];

    private static string ResolveRiskLevel(CarDataVehicleProfile vehicle, KnowledgeBaseArticle kbArticle)
    {
        if (kbArticle.RequiresDealerVisit)
        {
            return DiagnosticRiskLevel.Critical;
        }

        if (!vehicle.IDriveDataPrivacyAllServices || vehicle.LastSyncHoursAgo > 24)
        {
            return DiagnosticRiskLevel.Warning;
        }

        return DiagnosticRiskLevel.Optimal;
    }

    private static IReadOnlyList<MapPointItem> BuildMapPoints(
        CarDataVehicleProfile vehicle,
        RegionalBackendStatus regionalStatus) =>
    [
        new MapPointItem(
            Label: $"Ultima locație vehicul: {vehicle.Model} (Sync: acum {vehicle.LastSyncHoursAgo}h)",
            Lat: vehicle.LastKnownLat,
            Lng: vehicle.LastKnownLng,
            Category: !vehicle.IDriveDataPrivacyAllServices || vehicle.LastSyncHoursAgo > 24 ? "ALERT" : "START"),
        new MapPointItem(
            Label: $"Nod Regional ConnectedDrive ({vehicle.Country} - {regionalStatus.ESimRoamingStatus})",
            Lat: 46.5667,
            Lng: 23.7833,
            Category: "STATION"),
        new MapPointItem(
            Label: "Service Autorizat BMW / Apan Motors & Auto Transilvania",
            Lat: 46.7530,
            Lng: 23.5360,
            Category: "DESTINATION"),
    ];
}
