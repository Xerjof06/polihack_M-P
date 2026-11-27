using System.Text.Json;

using Bmw.Application.Diagnostics;
using Bmw.Domain.Diagnostics;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using OpenAI.Chat;

namespace Bmw.Infrastructure.Ai;

internal sealed class OpenAiCompletionClient(
    IConfiguration configuration,
    ILogger<OpenAiCompletionClient> logger) : IAiCompletionClient
{
    private const string DefaultModel = "gpt-4o-mini";
    private const string PlaceholderKey = "PUNE_CHEIA_OPENAI_AICI";

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    private readonly string _apiKey = configuration["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty;
    private readonly string _model = configuration["OpenAI:Model"] ?? DefaultModel;

    public async Task<AiAnalysisResponseDto?> CompleteWithMcpToolsAsync(
        AiAnalysisRequestDto request,
        IBmwMcpToolbox toolbox,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(toolbox);

        if (string.IsNullOrWhiteSpace(_apiKey) || string.Equals(_apiKey, PlaceholderKey, StringComparison.Ordinal))
        {
            logger.MissingOpenAiKey();

            return null;
        }

        try
        {
            return await ExecuteChatCompletionAsync(request, toolbox, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.OpenAiCompletionFailed(ex);

            return null;
        }
    }

    private async Task<AiAnalysisResponseDto?> ExecuteChatCompletionAsync(
        AiAnalysisRequestDto request,
        IBmwMcpToolbox toolbox,
        CancellationToken cancellationToken)
    {
        var client = new ChatClient(_model, _apiKey);
        var executedTools = new List<McpToolCallItem>();
        DealerTicketItem? generatedTicket = null;

        List<ChatMessage> messages =
        [
            new SystemChatMessage(BuildSystemPrompt()),
            new UserChatMessage($"Vehicul: {request.VehicleId} | Scenariu: {request.ScenarioName} | Simptom raportat: {request.SymptomInput}"),
        ];

        var options = new ChatCompletionOptions();

        foreach (ChatTool tool in GetOpenAiChatTools())
        {
            options.Tools.Add(tool);
        }

        ChatCompletion completion = await client.CompleteChatAsync(messages, options, cancellationToken);

        int toolLoopGuard = 0;

        while (completion.FinishReason == ChatFinishReason.ToolCalls
            && completion.ToolCalls.Count > 0
            && toolLoopGuard < 3)
        {
            toolLoopGuard++;
            messages.Add(new AssistantChatMessage(completion));

            foreach (ChatToolCall toolCall in completion.ToolCalls)
            {
                (string toolResultJson, McpToolCallItem mcpTrace, DealerTicketItem? ticketIfAny) = ExecuteMcpTool(
                    toolCall.FunctionName,
                    toolCall.FunctionArguments.ToString(),
                    request,
                    toolbox);

                executedTools.Add(mcpTrace);

                if (ticketIfAny is not null)
                {
                    generatedTicket = ticketIfAny;
                }

                messages.Add(new ToolChatMessage(toolCall.Id, toolResultJson));
            }

            completion = await client.CompleteChatAsync(messages, options, cancellationToken);
        }

        return ParseCompletion(completion, request, toolbox, executedTools, generatedTicket);
    }

    private static AiAnalysisResponseDto? ParseCompletion(
        ChatCompletion completion,
        AiAnalysisRequestDto request,
        IBmwMcpToolbox toolbox,
        List<McpToolCallItem> executedTools,
        DealerTicketItem? generatedTicket)
    {
        string rawJson = completion.Content.FirstOrDefault()?.Text?.Trim() ?? string.Empty;

        if (rawJson.StartsWith("```", StringComparison.Ordinal))
        {
            rawJson = rawJson
                .Replace("```json", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("```", string.Empty, StringComparison.Ordinal)
                .Trim();
        }

        if (string.IsNullOrWhiteSpace(rawJson))
        {
            return null;
        }

        AiAnalysisResponseDto? parsed = JsonSerializer.Deserialize<AiAnalysisResponseDto>(rawJson, _jsonOptions);

        if (parsed is null)
        {
            return null;
        }

        IReadOnlyList<McpToolCallItem> finalTools = parsed.McpToolsExecuted.Count > 0
            ? parsed.McpToolsExecuted
            : executedTools;

        if (finalTools.Count == 0)
        {
            return null;
        }

        DealerTicketItem finalTicket = parsed.GeneratedTicket
            ?? generatedTicket
            ?? toolbox.GenerateDealerTicket(request.VehicleId ?? string.Empty, parsed.Summary);

        return parsed with
        {
            McpToolsExecuted = finalTools,
            GeneratedTicket = finalTicket,
        };
    }

    private static (string ToolResultJson, McpToolCallItem Trace, DealerTicketItem? Ticket) ExecuteMcpTool(
        string toolName,
        string argumentsJson,
        AiAnalysisRequestDto request,
        IBmwMcpToolbox toolbox)
    {
        using JsonDocument doc = string.IsNullOrWhiteSpace(argumentsJson)
            ? JsonDocument.Parse("{}")
            : JsonDocument.Parse(argumentsJson);

        JsonElement root = doc.RootElement;

        switch (toolName)
        {
            case McpToolNames.GetVehicleCarData:
                {
                    string vehicleId = ReadString(root, "vehicleId", request.VehicleId ?? string.Empty);
                    CarDataVehicleProfile profile = toolbox.GetVehicleCarData(vehicleId);
                    string json = JsonSerializer.Serialize(profile, _jsonOptions);
                    string summary = $"{profile.Model} | {profile.OsVersion} | Sync: acum {profile.LastSyncHoursAgo}h | DataPrivacyAllServices: {profile.IDriveDataPrivacyAllServices} | Cota EU Data Act: {profile.CarDataQuotaUsed}/{profile.CarDataQuotaLimit}";

                    return (json, new McpToolCallItem(toolName, argumentsJson, summary), null);
                }

            case McpToolNames.SearchReleaseNotesAndFaq:
                {
                    string symptom = ReadString(root, "symptom", request.SymptomInput);
                    string osVersion = ReadString(root, "osVersion", "OS 9");
                    string country = ReadString(root, "country", "RO");
                    KnowledgeBaseArticle kb = toolbox.SearchReleaseNotesAndFaq(symptom, osVersion, country);
                    string json = JsonSerializer.Serialize(kb, _jsonOptions);
                    string summary = $"[{kb.ReleaseNoteRef}] {kb.Title} (Cauza: {kb.Category})";

                    return (json, new McpToolCallItem(toolName, argumentsJson, summary), null);
                }

            case McpToolNames.CheckBackendAndRegionalStatus:
                {
                    string country = ReadString(root, "country", "RO");
                    string origin = ReadString(root, "originMarket", "EU");
                    RegionalBackendStatus status = toolbox.CheckBackendAndRegionalStatus(country, origin);
                    string json = JsonSerializer.Serialize(status, _jsonOptions);
                    string summary = $"Server: {status.ConnectedDriveServerStatus} | eSIM: {status.ESimRoamingStatus}";

                    return (json, new McpToolCallItem(toolName, argumentsJson, summary), null);
                }

            default:
                {
                    string vehicleId = ReadString(root, "vehicleId", request.VehicleId ?? string.Empty);
                    string diag = ReadString(root, "diagnosisSummary", request.SymptomInput);
                    DealerTicketItem ticket = toolbox.GenerateDealerTicket(vehicleId, diag);
                    string json = JsonSerializer.Serialize(ticket, _jsonOptions);
                    string summary = $"Tichet {ticket.TicketId} generat ({ticket.RootCauseCategory})";

                    return (json, new McpToolCallItem(McpToolNames.GenerateDealerTicket, argumentsJson, summary), ticket);
                }
        }
    }

    private static string ReadString(JsonElement root, string propertyName, string fallback) =>
        root.TryGetProperty(propertyName, out JsonElement property)
            ? property.GetString() ?? fallback
            : fallback;

    private static IReadOnlyList<ChatTool> GetOpenAiChatTools() =>
    [
        ChatTool.CreateFunctionTool(
            functionName: McpToolNames.GetVehicleCarData,
            functionDescription: "Citeste telemetria vehiculului din API-ul BMW CarData (cota apeluri 50/24h EU Data Act, vechime sync, versiune OS, stare Data Privacy in iDrive).",
            functionParameters: BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "vehicleId": { "type": "string", "description": "ID-ul sau modelul vehiculului (ex: bmw-x3-g45, bmw-i4-edrive40, bmw-x5-g05-us)" }
              },
              "required": ["vehicleId"]
            }
            """)),
        ChatTool.CreateFunctionTool(
            functionName: McpToolNames.SearchReleaseNotesAndFaq,
            functionDescription: "Cauta in baza de cunostinte BMW Release Notes (03/26, 07/26) si FAQ cauzele pentru simptomele raportate.",
            functionParameters: BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "symptom": { "type": "string", "description": "Simptomul raportat de utilizator" },
                "osVersion": { "type": "string", "description": "Versiunea iDrive OS a masinii" },
                "country": { "type": "string", "description": "Codul tarii (RO, DE)" }
              },
              "required": ["symptom", "osVersion", "country"]
            }
            """)),
        ChatTool.CreateFunctionTool(
            functionName: McpToolNames.CheckBackendAndRegionalStatus,
            functionDescription: "Verifica starea serverelor regionale ConnectedDrive, latenta 'sending to vehicle' si restrictiile de roaming eSIM (Vodafone NL sau import SUA).",
            functionParameters: BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "country": { "type": "string", "description": "Codul tarii curente (ex: RO, DE)" },
                "originMarket": { "type": "string", "description": "Piata de origine a vehiculului (EU sau US)" }
              },
              "required": ["country", "originMarket"]
            }
            """)),
        ChatTool.CreateFunctionTool(
            functionName: McpToolNames.GenerateDealerTicket,
            functionDescription: "Genereaza un tichet tehnic structurat (DealerTicketItem) pentru BMW Customer Care / Service.",
            functionParameters: BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "vehicleId": { "type": "string", "description": "ID-ul vehiculului" },
                "diagnosisSummary": { "type": "string", "description": "Rezumatul diagnozei tehnice" }
              },
              "required": ["vehicleId", "diagnosisSummary"]
            }
            """)),
    ];

    private static string BuildSystemPrompt() => """
        Esti BMW Connected Services Doctor & Feature Navigator, un agent AI de diagnoza conectata bazat pe arhitectura MCP (Model Context Protocol).
        Foloseste uneltele MCP puse la dispozitie (get_vehicle_cardata, search_release_notes_and_faq, check_backend_and_regional_status, generate_dealer_ticket)
        pentru a investiga cauza exacta a problemei raportate de client si a genera un tichet tehnic pentru dealer.

        Dupa apelarea uneltelor, raspunde STRICT in format JSON valid (fara blocuri markdown ```json), respectand schema:
        {
          "isFallback": false,
          "summary": "Diagnoza clara si concisa in limba romana (max 2-3 fraze)",
          "riskOrEfficiencyLevel": "OPTIMAL | WARNING | CRITICAL",
          "recommendedActions": [
            { "title": "Titlu pas", "description": "Instructiune exacta in iDrive / My BMW App", "priority": "HIGH | MEDIUM | LOW" }
          ],
          "mapPoints": [
            { "label": "Nume Punct", "lat": 46.7712, "lng": 23.6236, "category": "START | STATION | ALERT | DESTINATION" }
          ],
          "mcpToolsExecuted": [
            { "toolName": "get_vehicle_cardata", "arguments": "{\"vehicleId\":\"...\"}", "resultSummary": "Rezumat scurt" }
          ],
          "generatedTicket": {
            "ticketId": "BMW-CD-2026-...",
            "vinModel": "Model + VIN",
            "rootCauseCategory": "CATEGORIE_CAUZA",
            "technicalPayload": "{...}"
          }
        }
        """;
}
