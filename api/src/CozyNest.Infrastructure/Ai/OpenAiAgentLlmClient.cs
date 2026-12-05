using System.Text.Json;

using CozyNest.Application.Agent;
using CozyNest.Application.RealEstate;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

using OpenAI.Chat;

namespace CozyNest.Infrastructure.Ai;

internal sealed class OpenAiAgentLlmClient(
    IConfiguration configuration,
    ILogger<OpenAiAgentLlmClient> logger) : IAgentLlmClient
{
    private const string DefaultModel = "gpt-4o-mini";
    private const string PlaceholderKey = "your_openai_api_key_here";

    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly string _apiKey = configuration["OpenAI:ApiKey"] ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY") ?? string.Empty;
    private readonly string _model = configuration["OpenAI:Model"] ?? DefaultModel;

    public async Task<AgentTurnResult?> CompleteTurnAsync(
        string userPrompt,
        string? inspirationImageDataUrl,
        AgUiSharedStateItem currentState,
        ICozyNestAgentTools tools,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(currentState);
        ArgumentNullException.ThrowIfNull(tools);

        if (string.IsNullOrWhiteSpace(_apiKey)
            || string.Equals(_apiKey, PlaceholderKey, StringComparison.Ordinal)
            || _apiKey.StartsWith("PUNE_", StringComparison.OrdinalIgnoreCase))
        {
            logger.MissingOpenAiKey();

            return null;
        }

        try
        {
            return await ExecuteChatCompletionAsync(userPrompt, inspirationImageDataUrl, currentState, tools, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.OpenAiCompletionFailed(ex);

            return null;
        }
    }

    private async Task<AgentTurnResult?> ExecuteChatCompletionAsync(
        string userPrompt,
        string? inspirationImageDataUrl,
        AgUiSharedStateItem currentState,
        ICozyNestAgentTools tools,
        CancellationToken cancellationToken)
    {
        var client = new ChatClient(_model, _apiKey);
        List<AgentToolCallRecord> executedTools = [];
        List<object> a2uiPayloads = [];
        AgUiSharedStateItem nextState = currentState;
        AgentToolCallRecord? frontendAction = null;
        ViewingBookingDraftItem? interruptDraft = null;

        string stateSummary = JsonSerializer.Serialize(new
        {
            currentState.Mode,
            currentState.Filters,
            currentState.FavoriteIds,
            currentState.RejectedIds,
            currentState.SelectedPropertyId,
            currentState.ComparisonIds,
            currentState.ActiveView,
            VisibleCount = currentState.Listings.Count,
            VisibleTopIds = currentState.Listings.Take(5).Select(p => new { p.Id, p.Title, p.Price, p.NeighborhoodName }),
        }, _jsonOptions);

        List<ChatMessageContentPart> userParts =
        [
            ChatMessageContentPart.CreateTextPart($"Stare curentă UI: {stateSummary}\nCerere utilizator: {userPrompt}"),
        ];

        if (!string.IsNullOrWhiteSpace(inspirationImageDataUrl) && Uri.TryCreate(inspirationImageDataUrl, UriKind.Absolute, out Uri? imageUri))
        {
            userParts.Add(ChatMessageContentPart.CreateImagePart(imageUri));
        }

        List<ChatMessage> messages =
        [
            new SystemChatMessage(BuildSystemPrompt()),
            new UserChatMessage(userParts),
        ];

        var options = new ChatCompletionOptions();

        foreach (ChatTool tool in GetChatTools())
        {
            options.Tools.Add(tool);
        }

        ChatCompletion completion = await client.CompleteChatAsync(messages, options, cancellationToken);
        int loopCount = 0;

        while (completion.FinishReason == ChatFinishReason.ToolCalls && completion.ToolCalls.Count > 0 && loopCount < 4)
        {
            loopCount++;
            messages.Add(new AssistantChatMessage(completion));

            foreach (ChatToolCall call in completion.ToolCalls)
            {
                string argsJson = call.FunctionArguments.ToString();
                (string toolJson, nextState, AgentToolCallRecord? clientAction, ViewingBookingDraftItem? toolInterruptDraft) = await DispatchToolAsync(
                    call.FunctionName,
                    argsJson,
                    nextState,
                    tools,
                    a2uiPayloads,
                    cancellationToken);

                executedTools.Add(new AgentToolCallRecord(call.FunctionName, argsJson, toolJson));

                if (clientAction is not null)
                {
                    frontendAction = clientAction;
                }

                if (toolInterruptDraft is not null)
                {
                    interruptDraft = toolInterruptDraft;
                }

                messages.Add(new ToolChatMessage(call.Id, toolJson));
            }

            completion = await client.CompleteChatAsync(messages, options, cancellationToken);
        }

        string reply = completion.Content.FirstOrDefault()?.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(reply))
        {
            return null;
        }

        a2uiPayloads.Add(new { type = "QuickChips", chips = nextState.QuickChips });

        return new AgentTurnResult(reply, nextState, executedTools, a2uiPayloads, frontendAction, interruptDraft);
    }

    private static async Task<(string ResultJson, AgUiSharedStateItem NextState, AgentToolCallRecord? ClientAction, ViewingBookingDraftItem? InterruptDraft)> DispatchToolAsync(
        string toolName,
        string argsJson,
        AgUiSharedStateItem state,
        ICozyNestAgentTools tools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        using JsonDocument doc = string.IsNullOrWhiteSpace(argsJson) ? JsonDocument.Parse("{}") : JsonDocument.Parse(argsJson);
        JsonElement root = doc.RootElement;

        switch (toolName)
        {
            case CozyNestToolNames.SearchProperties:
                {
                    PropertyFilterQuery? parsedQuery = JsonSerializer.Deserialize<PropertyFilterQuery>(argsJson, _jsonOptions);
                    IReadOnlyList<string> mergedExcludes = MergeIds(parsedQuery?.ExcludeIds, state.RejectedIds);
                    PropertyFilterQuery effectiveQuery = MergeFilters(state.Filters, parsedQuery, state.Mode, mergedExcludes);
                    HashSet<string> rejectedSet = mergedExcludes.ToHashSet(StringComparer.OrdinalIgnoreCase);

                    IReadOnlyList<PropertyResponseDto> results =
                    [
                        .. (await tools.SearchProperties(effectiveQuery, cancellationToken))
                            .Where(p => !rejectedSet.Contains(p.Id)),
                    ];

                    if (results.Count > 0)
                    {
                        a2uiPayloads.Add(new
                        {
                            type = "PropertyRecommendations",
                            items = InlinePropertyCardMapper.BuildTopCards(results, 3),
                        });
                    }

                    AgUiSharedStateItem nextState = state with
                    {
                        Mode = effectiveQuery.Mode ?? state.Mode,
                        Filters = effectiveQuery,
                        Listings = results,
                        ActiveView = "grid",
                    };
                    string resultJson = JsonSerializer.Serialize(new { count = results.Count, top = results.Take(5) }, _jsonOptions);
                    var action = new AgentToolCallRecord(CozyNestToolNames.FrontendUpdateFilters, JsonSerializer.Serialize(effectiveQuery, _jsonOptions), "{}");

                    return (resultJson, nextState, action, null);
                }

            case CozyNestToolNames.AnalyzePropertyPricing:
                {
                    string propertyId = root.TryGetProperty("propertyId", out JsonElement idEl) ? idEl.GetString() ?? string.Empty : string.Empty;

                    if (state.RejectedIds.Contains(propertyId, StringComparer.OrdinalIgnoreCase))
                    {
                        return ("{\"error\":\"property-rejected\"}", state, null, null);
                    }

                    PropertyAnalysisResponseDto? analysis = await tools.AnalyzePropertyPricing(propertyId, cancellationToken);

                    if (analysis is null)
                    {
                        return ("{\"error\":\"not-found\"}", state, null, null);
                    }

                    a2uiPayloads.Add(new { type = "FairPriceCard", analysis = analysis.FairPrice });
                    a2uiPayloads.Add(new { type = "TrueCostCard", breakdown = analysis.TrueCost });
                    bool hasRedFlags = analysis.Property.RedFlags.Count > 0;
                    AgUiSharedStateItem nextState = state with
                    {
                        SelectedPropertyId = propertyId,
                        ActiveView = "detail",
                        ActiveAnalysis = analysis,
                        HighlightedRedFlagPropertyId = hasRedFlags ? propertyId : null,
                    };
                    AgentToolCallRecord action = hasRedFlags
                        ? new AgentToolCallRecord(CozyNestToolNames.FrontendHighlightRedFlags, JsonSerializer.Serialize(new { propertyId, redFlags = analysis.Property.RedFlags }, _jsonOptions), "{}")
                        : new AgentToolCallRecord(CozyNestToolNames.FrontendFocusProperty, JsonSerializer.Serialize(new { propertyId }, _jsonOptions), "{}");

                    return (JsonSerializer.Serialize(analysis, _jsonOptions), nextState, action, null);
                }

            case CozyNestToolNames.GetNeighborhoodInsights:
                {
                    string neighborhoodId = root.TryGetProperty("neighborhoodId", out JsonElement idEl) ? idEl.GetString() ?? "gheorgheni" : "gheorgheni";
                    NeighborhoodResponseDto? neighborhood = await tools.GetNeighborhoodInsights(neighborhoodId, cancellationToken);

                    return (JsonSerializer.Serialize(neighborhood, _jsonOptions), state, null, null);
                }

            case CozyNestToolNames.CompareProperties:
                {
                    List<string> ids = [];

                    if (root.TryGetProperty("propertyIds", out JsonElement idsEl) && idsEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (JsonElement item in idsEl.EnumerateArray())
                        {
                            if (item.ValueKind == JsonValueKind.String
                                && item.GetString() is { } value
                                && !state.RejectedIds.Contains(value, StringComparer.OrdinalIgnoreCase))
                            {
                                ids.Add(value);
                            }
                        }
                    }

                    PropertyComparisonResponseDto? comparison = await tools.CompareProperties(ids, cancellationToken);

                    if (comparison is null)
                    {
                        return ("{\"error\":\"invalid-comparison\"}", state, null, null);
                    }

                    a2uiPayloads.Add(new { type = "PropertyComparator", comparison });
                    AgUiSharedStateItem nextState = state with
                    {
                        ComparisonIds = ids,
                        ActiveView = "compare",
                        ActiveComparison = comparison,
                    };
                    var action = new AgentToolCallRecord(CozyNestToolNames.FrontendOpenComparisonView, JsonSerializer.Serialize(new { propertyIds = ids }, _jsonOptions), "{}");

                    return (JsonSerializer.Serialize(comparison, _jsonOptions), nextState, action, null);
                }

            case CozyNestToolNames.PrepareViewingBooking:
                {
                    string propertyId = root.TryGetProperty("propertyId", out JsonElement idEl) ? idEl.GetString() ?? string.Empty : string.Empty;

                    if (state.RejectedIds.Contains(propertyId, StringComparer.OrdinalIgnoreCase))
                    {
                        return ("{\"error\":\"property-rejected\"}", state, null, null);
                    }

                    ViewingBookingDraftItem? draft = await tools.PrepareViewingBooking(propertyId, null, cancellationToken);

                    if (draft is null)
                    {
                        return ("{\"error\":\"not-found\"}", state, null, null);
                    }

                    a2uiPayloads.Add(new { type = "ViewingConfirmationForm", draft });
                    AgUiSharedStateItem nextState = state with { SelectedPropertyId = propertyId, PendingViewingDraft = draft };
                    var action = new AgentToolCallRecord(CozyNestToolNames.FrontendConfirmViewingBooking, JsonSerializer.Serialize(draft, _jsonOptions), "{}");

                    return (JsonSerializer.Serialize(draft, _jsonOptions), nextState, action, draft);
                }

            default:
                return ("{\"error\":\"unknown-tool\"}", state, null, null);
        }
    }

    private static IReadOnlyList<ChatTool> GetChatTools() =>
    [
        ChatTool.CreateFunctionTool(
            CozyNestToolNames.SearchProperties,
            "Caută proprietăți din Cluj-Napoca în baza PostgreSQL după mod (all/rent/buy), buget maxim, suprafață minimă, camere, cartier, searchQuery, vibeTags, petFriendly, centralHeatingOnly și workFromHomeReady.",
            BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "mode": { "type": "string", "enum": ["all", "rent", "buy"] },
                "maxPrice": { "type": "number" },
                "minSqm": { "type": "integer" },
                "rooms": { "type": "integer" },
                "neighborhoodId": { "type": "string" },
                "searchQuery": { "type": "string" },
                "vibeTags": { "type": "array", "items": { "type": "string" } },
                "petFriendly": { "type": "boolean" },
                "centralHeatingOnly": { "type": "boolean" },
                "workFromHomeReady": { "type": "boolean" }
              }
            }
            """)),
        ChatTool.CreateFunctionTool(
            CozyNestToolNames.AnalyzePropertyPricing,
            "Calculează determinist prețul corect față de media cartierului, argumentul de negociere, costurile reale de iarnă/renovare și semnalele de risc.",
            BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "propertyId": { "type": "string" }
              },
              "required": ["propertyId"]
            }
            """)),
        ChatTool.CreateFunctionTool(
            CozyNestToolNames.GetNeighborhoodInsights,
            "Returnează scorurile de dezvoltare, liniște, transport și proiectele viitoare pentru un cartier din Cluj-Napoca.",
            BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "neighborhoodId": { "type": "string" }
              },
              "required": ["neighborhoodId"]
            }
            """)),
        ChatTool.CreateFunctionTool(
            CozyNestToolNames.CompareProperties,
            "Compară 2-3 proprietăți față în față după preț corect, cost real și scor cozy.",
            BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "propertyIds": { "type": "array", "items": { "type": "string" }, "minItems": 2, "maxItems": 3 }
              },
              "required": ["propertyIds"]
            }
            """)),
        ChatTool.CreateFunctionTool(
            CozyNestToolNames.PrepareViewingBooking,
            "Pregătește o cerere de vizionare și un mesaj de negociere pentru aprobare umană (HITL).",
            BinaryData.FromString("""
            {
              "type": "object",
              "properties": {
                "propertyId": { "type": "string" }
              },
              "required": ["propertyId"]
            }
            """)),
    ];

    private static string BuildSystemPrompt() => """
        Ești Asistentul Imobiliar Domo / CozyNest pentru Cluj-Napoca.
        Răspunde EXCLUSIV în limba română, ultra-concis (1-2 fraze scurte, stil direct „izi”, fără pereți de text sau introduceri inutile).
        Cardurile vizuale cu proprietăți se randează automat prin A2UI — nu repeta în text liste lungi cu adrese, suprafețe sau prețuri.
        Nu inventa niciodată cifre — apelează întotdeauna uneltele deterministe puse la dispoziție.
        Respectă strict starea partajată (Stare curentă UI):
        - Modul activ poate fi "all" (Toate), "rent" (Închiriere) sau "buy" (Cumpărare); păstrează filtrele manuale din Filters dacă utilizatorul nu cere explicit modificarea lor.
        - Nu include și nu recomanda niciodată proprietăți din RejectedIds.
        - Ține cont de FavoriteIds, ComparisonIds și SelectedPropertyId când utilizatorul cere analize, comparații sau vizionări.
        - Dacă filtrele manuale lasă 0 sau 1 rezultat (VisibleCount <= 1), testează prin searchProperties un compromis concret (ex: extindere buget +15-20% sau eliminarea filtrului de cartier) și propune-l scurt cu cifre reale.
        Când utilizatorul încarcă o fotografie de inspirație, extrage tag-uri de vibe (ex: cozy, scandinavian, bright, modern, quiet) și apelează searchProperties.
        """;

    private static PropertyFilterQuery MergeFilters(
        PropertyFilterQuery current,
        PropertyFilterQuery? requested,
        string currentMode,
        IReadOnlyList<string> mergedExcludes)
    {
        if (requested is null)
        {
            return current with { ExcludeIds = mergedExcludes };
        }

        return new PropertyFilterQuery(
            Mode: requested.Mode ?? current.Mode ?? currentMode,
            MaxPrice: requested.MaxPrice ?? current.MaxPrice,
            MinSqm: requested.MinSqm ?? current.MinSqm,
            Rooms: requested.Rooms ?? current.Rooms,
            NeighborhoodId: requested.NeighborhoodId ?? current.NeighborhoodId,
            VibeTags: requested.VibeTags is { Count: > 0 } ? requested.VibeTags : current.VibeTags,
            PetFriendly: requested.PetFriendly || current.PetFriendly,
            CentralHeatingOnly: requested.CentralHeatingOnly || current.CentralHeatingOnly,
            WorkFromHomeReady: requested.WorkFromHomeReady || current.WorkFromHomeReady,
            ExcludeIds: mergedExcludes,
            SearchQuery: requested.SearchQuery ?? current.SearchQuery);
    }

    private static IReadOnlyList<string> MergeIds(IReadOnlyList<string>? first, IReadOnlyList<string>? second) =>
        [
            .. (first ?? [])
                .Concat(second ?? [])
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
}
