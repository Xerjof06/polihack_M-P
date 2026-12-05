using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

using CozyNest.Application.RealEstate;
using CozyNest.Domain.RealEstate;

using Microsoft.Extensions.Logging;

namespace CozyNest.Application.Agent;

internal sealed partial class CozyNestAgentOrchestrator(
    ICozyNestAgentTools tools,
    IViewingService viewingService,
    IAgentLlmClient llmClient,
    ILogger<CozyNestAgentOrchestrator> logger) : ICozyNestAgentOrchestrator
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public async IAsyncEnumerable<AgUiStreamEvent> RunAsync(
        AgUiRunInputDto input,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        string threadId = string.IsNullOrWhiteSpace(input.ThreadId) ? Guid.NewGuid().ToString("N") : input.ThreadId;
        string runId = string.IsNullOrWhiteSpace(input.RunId) ? Guid.NewGuid().ToString("N") : input.RunId;

        yield return new AgUiStreamEvent("RUN_STARTED", ThreadId: threadId, RunId: runId);
        yield return new AgUiStreamEvent("STEP_STARTED", StepName: "Sincronizare context CozyNest");

        AgUiSharedStateItem currentState = await HydrateStateAsync(input.State, cancellationToken);
        string userPrompt = ExtractLatestUserPrompt(input.Messages);
        (string? imageDataUrl, IReadOnlyList<string> imageHints) = ExtractInspirationAttachment(input.ForwardedProps);

        yield return new AgUiStreamEvent("STEP_FINISHED", StepName: "Sincronizare context CozyNest");
        yield return new AgUiStreamEvent("STEP_STARTED", StepName: "Evaluare imobiliară & calcule deterministe");

        AgentTurnResult? turnResult = await llmClient.CompleteTurnAsync(
            userPrompt,
            imageDataUrl,
            currentState,
            tools,
            cancellationToken);

        if (turnResult is null)
        {
            logger.RunningDeterministicFallback();
            turnResult = await RunDeterministicTurnAsync(userPrompt, imageDataUrl, imageHints, currentState, cancellationToken);
        }

        yield return new AgUiStreamEvent("STEP_FINISHED", StepName: "Evaluare imobiliară & calcule deterministe");

        string assistantMessageId = $"msg-{Guid.NewGuid():N}";

        foreach (AgentToolCallRecord backendTool in turnResult.ExecutedBackendTools)
        {
            string callId = $"call-{Guid.NewGuid():N}";
            yield return new AgUiStreamEvent("TOOL_CALL_START", ToolCallId: callId, ToolCallName: backendTool.ToolName, ParentMessageId: assistantMessageId);
            yield return new AgUiStreamEvent("TOOL_CALL_ARGS", ToolCallId: callId, Delta: backendTool.ArgumentsJson);
            yield return new AgUiStreamEvent("TOOL_CALL_END", ToolCallId: callId);
            yield return new AgUiStreamEvent(
                "TOOL_CALL_RESULT",
                MessageId: $"tool-{Guid.NewGuid():N}",
                ToolCallId: callId,
                Content: backendTool.ResultJson,
                Role: "tool");
        }

        yield return new AgUiStreamEvent("STATE_SNAPSHOT", Snapshot: turnResult.UpdatedState);

        foreach (object payload in turnResult.A2UiPayloads)
        {
            yield return new AgUiStreamEvent("CUSTOM", Name: "a2ui", Value: payload);
        }

        if (turnResult.FrontendActionToTrigger is { } frontendAction)
        {
            string clientCallId = $"client-{Guid.NewGuid():N}";
            yield return new AgUiStreamEvent("TOOL_CALL_START", ToolCallId: clientCallId, ToolCallName: frontendAction.ToolName, ParentMessageId: assistantMessageId);
            yield return new AgUiStreamEvent("TOOL_CALL_ARGS", ToolCallId: clientCallId, Delta: frontendAction.ArgumentsJson);
            yield return new AgUiStreamEvent("TOOL_CALL_END", ToolCallId: clientCallId);
        }

        yield return new AgUiStreamEvent("TEXT_MESSAGE_START", MessageId: assistantMessageId, Role: "assistant");

        foreach (string chunk in ChunkReply(turnResult.AssistantReply))
        {
            yield return new AgUiStreamEvent("TEXT_MESSAGE_CONTENT", MessageId: assistantMessageId, Delta: chunk);
        }

        yield return new AgUiStreamEvent("TEXT_MESSAGE_END", MessageId: assistantMessageId);
        yield return new AgUiStreamEvent("RUN_FINISHED", ThreadId: threadId, RunId: runId);
    }

    private async Task<AgUiSharedStateItem> HydrateStateAsync(JsonElement? stateElement, CancellationToken cancellationToken)
    {
        AgUiSharedStateItem? parsed = null;

        if (stateElement is { ValueKind: JsonValueKind.Object } element)
        {
            try
            {
                parsed = element.Deserialize<AgUiSharedStateItem>(_jsonOptions);
            }
            catch (JsonException)
            {
                parsed = null;
            }
        }

        IReadOnlyList<ViewingRequestResponseDto> viewings = await viewingService.GetAll(cancellationToken);

        if (parsed is not null)
        {
            return parsed with
            {
                ScheduledViewings = viewings,
                Filters = parsed.Filters ?? new PropertyFilterQuery(Mode: parsed.Mode),
            };
        }

        var defaultFilters = new PropertyFilterQuery(Mode: ListingModes.Rent);
        IReadOnlyList<PropertyResponseDto> initialListings = await tools.SearchProperties(defaultFilters, cancellationToken);

        return new AgUiSharedStateItem(
            Mode: ListingModes.Rent,
            Filters: defaultFilters,
            Listings: initialListings,
            FavoriteIds: [],
            RejectedIds: [],
            SelectedPropertyId: null,
            ComparisonIds: [],
            ActiveView: "grid",
            ScheduledViewings: viewings,
            QuickChips: DefaultChips(ListingModes.Rent),
            ActiveAnalysis: null,
            ActiveComparison: null,
            HighlightedRedFlagPropertyId: null,
            PendingViewingDraft: null);
    }

    private async Task<AgentTurnResult> RunDeterministicTurnAsync(
        string prompt,
        string? imageDataUrl,
        IReadOnlyList<string> imageHints,
        AgUiSharedStateItem state,
        CancellationToken cancellationToken)
    {
        string normalized = prompt.ToLowerInvariant();
        List<AgentToolCallRecord> executedTools = [];
        List<object> a2uiPayloads = [];

        if (!string.IsNullOrWhiteSpace(imageDataUrl) || imageHints.Count > 0 || normalized.Contains("poză") || normalized.Contains("inspiraț"))
        {
            return await HandleInspirationSearchAsync(imageHints, state, executedTools, a2uiPayloads, cancellationToken);
        }

        if (ContainsAny(normalized, "vizionar", "programeaz", "rezerv", "ofert", "proprietar", "mesaj"))
        {
            return await HandleViewingBookingAsync(state, executedTools, a2uiPayloads, cancellationToken);
        }

        if (ContainsAny(normalized, "compar", "versus", "vs", "diferenț"))
        {
            return await HandleComparisonAsync(state, executedTools, a2uiPayloads, cancellationToken);
        }

        if (ContainsAny(normalized, "cartier", "zonă", "zona", "potențial", "potential", "proiecte", "metrou"))
        {
            return await HandleNeighborhoodInsightsAsync(normalized, state, executedTools, a2uiPayloads, cancellationToken);
        }

        if (ContainsAny(normalized, "preț", "pret", "corect", "cost", "iarn", "factur", "red flag", "capcan", "negoci", "analiz"))
        {
            return await HandlePropertyAnalysisAsync(state, executedTools, a2uiPayloads, cancellationToken);
        }

        return await HandleSearchAndFilterAsync(normalized, state, executedTools, a2uiPayloads, cancellationToken);
    }

    private async Task<AgentTurnResult> HandleInspirationSearchAsync(
        IReadOnlyList<string> imageHints,
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        List<string> extractedVibes = imageHints.Count > 0
            ? [.. imageHints]
            : ["cozy", "scandinavian", "bright"];

        PropertyFilterQuery nextFilters = state.Filters with
        {
            Mode = state.Mode,
            VibeTags = extractedVibes,
            ExcludeIds = state.RejectedIds,
        };

        IReadOnlyList<PropertyResponseDto> matches = await tools.SearchProperties(nextFilters, cancellationToken);
        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.SearchProperties,
            JsonSerializer.Serialize(nextFilters, _jsonOptions),
            JsonSerializer.Serialize(new { count = matches.Count, extractedVibes }, _jsonOptions)));

        IReadOnlyList<QuickChipItem> chips =
        [
            new("chip-central", "Doar centrală proprie", "Filtrează doar cu centrală proprie", "flame"),
            new("chip-pet", "Pet-friendly", "Arată doar apartamente pet-friendly", "heart"),
            new("chip-analyze", "Verifică prețul primului", "Analizează prețul corect pentru primul apartament", "scale"),
        ];

        a2uiPayloads.Add(new { type = "QuickChips", chips });

        AgUiSharedStateItem nextState = state with
        {
            Filters = nextFilters,
            Listings = matches,
            ActiveView = "grid",
            QuickChips = chips,
        };

        string reply = $"Am analizat atmosfera din fotografia de inspirație și am extras stilul: **{string.Join(", ", extractedVibes)}**. " +
                       $"Am găsit **{matches.Count} locuințe** în Cluj-Napoca fără mobilier învechit, ordonate după potrivirea de vibe.";

        return new AgentTurnResult(
            reply,
            nextState,
            executedTools,
            a2uiPayloads,
            new AgentToolCallRecord(CozyNestToolNames.FrontendUpdateFilters, JsonSerializer.Serialize(nextFilters, _jsonOptions), "{}"));
    }

    private async Task<AgentTurnResult> HandleSearchAndFilterAsync(
        string normalized,
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        PropertyFilterQuery nextFilters = ParseFiltersFromPrompt(normalized, state);
        string nextMode = nextFilters.Mode ?? state.Mode;

        IReadOnlyList<PropertyResponseDto> matches = await tools.SearchProperties(nextFilters, cancellationToken);
        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.SearchProperties,
            JsonSerializer.Serialize(nextFilters, _jsonOptions),
            JsonSerializer.Serialize(new { count = matches.Count }, _jsonOptions)));

        IReadOnlyList<QuickChipItem> chips = DefaultChips(nextMode);
        a2uiPayloads.Add(new { type = "QuickChips", chips });

        AgUiSharedStateItem nextState = state with
        {
            Mode = nextMode,
            Filters = nextFilters,
            Listings = matches,
            ActiveView = "grid",
            QuickChips = chips,
        };

        string modeLabel = string.Equals(nextMode, ListingModes.Rent, StringComparison.Ordinal) ? "de închiriat" : "de vânzare";
        string reply = matches.Count > 0
            ? $"Am actualizat căutarea pentru locuințe {modeLabel} în Cluj-Napoca: **{matches.Count} opțiuni** potrivite (excluzând locuințele respinse de tine). Top recomandare: **{matches[0].Title}** ({matches[0].Price:0} EUR, Vibe Match {matches[0].VibeMatchPercent}%)."
            : "Nu am găsit locuințe exact pe toate aceste criterii simultan. Încearcă să crești ușor bugetul sau să relaxezi filtrul de cartier.";

        return new AgentTurnResult(
            reply,
            nextState,
            executedTools,
            a2uiPayloads,
            new AgentToolCallRecord(CozyNestToolNames.FrontendUpdateFilters, JsonSerializer.Serialize(nextFilters, _jsonOptions), "{}"));
    }

    private async Task<AgentTurnResult> HandlePropertyAnalysisAsync(
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        string? targetId = state.SelectedPropertyId
            ?? (state.FavoriteIds.Count > 0 ? state.FavoriteIds[0] : null)
            ?? (state.Listings.Count > 0 ? state.Listings[0].Id : null);

        if (string.IsNullOrWhiteSpace(targetId))
        {
            return await HandleSearchAndFilterAsync("cozy", state, executedTools, a2uiPayloads, cancellationToken);
        }

        PropertyAnalysisResponseDto? analysis = await tools.AnalyzePropertyPricing(targetId, cancellationToken);

        if (analysis is null)
        {
            return await HandleSearchAndFilterAsync("cozy", state, executedTools, a2uiPayloads, cancellationToken);
        }

        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.AnalyzePropertyPricing,
            JsonSerializer.Serialize(new { propertyId = targetId }, _jsonOptions),
            JsonSerializer.Serialize(new { analysis.FairPrice.Verdict, analysis.FairPrice.DeltaPercent }, _jsonOptions)));

        a2uiPayloads.Add(new { type = "FairPriceCard", analysis = analysis.FairPrice });
        a2uiPayloads.Add(new { type = "TrueCostCard", breakdown = analysis.TrueCost });

        IReadOnlyList<QuickChipItem> chips =
        [
            new("chip-book", "Programează vizionare", "Pregătește programarea vizionării pentru acest apartament", "calendar"),
            new("chip-compare", "Compară cu altă opțiune", "Compară primele două apartamente", "columns"),
            new("chip-neighborhood", "Potențial cartier", $"Analizează cartierul {analysis.Neighborhood.Name}", "map"),
        ];
        a2uiPayloads.Add(new { type = "QuickChips", chips });

        bool hasRedFlags = analysis.Property.RedFlags.Count > 0;
        AgentToolCallRecord frontendAction = hasRedFlags
            ? new AgentToolCallRecord(
                CozyNestToolNames.FrontendHighlightRedFlags,
                JsonSerializer.Serialize(new { propertyId = targetId, redFlags = analysis.Property.RedFlags }, _jsonOptions),
                "{}")
            : new AgentToolCallRecord(
                CozyNestToolNames.FrontendFocusProperty,
                JsonSerializer.Serialize(new { propertyId = targetId }, _jsonOptions),
                "{}");

        AgUiSharedStateItem nextState = state with
        {
            SelectedPropertyId = targetId,
            ActiveView = "detail",
            ActiveAnalysis = analysis,
            HighlightedRedFlagPropertyId = hasRedFlags ? targetId : null,
            QuickChips = chips,
        };

        string redFlagNote = hasRedFlags
            ? $" ⚠️ Atenție la **{analysis.Property.RedFlags.Count} semnale de risc** detectate ({string.Join("; ", analysis.Property.RedFlags)})."
            : " Nu are semnale ascunse de risc.";

        string costNote = string.Equals(analysis.Property.Mode, ListingModes.Rent, StringComparison.Ordinal)
            ? $" Costul real lunar estimat iarna (chirie + utilități) este **{analysis.TrueCost.TotalMonthlyRentCost:0} EUR/lună**."
            : $" Costul estimat de renovare este **{analysis.TrueCost.EstimatedRenovationCost:0} EUR**, iar scorul de dezvoltare al zonei este **{analysis.TrueCost.DevelopmentPotentialScore}/10**.";

        string reply = $"Am rulat analiza deterministă pentru **{analysis.Property.Title}**: {analysis.FairPrice.NegotiationArgument}{costNote}{redFlagNote}";

        return new AgentTurnResult(reply, nextState, executedTools, a2uiPayloads, frontendAction);
    }

    private async Task<AgentTurnResult> HandleNeighborhoodInsightsAsync(
        string normalized,
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        string neighborhoodId = ResolveNeighborhoodId(normalized)
            ?? state.Filters.NeighborhoodId
            ?? (state.Listings.Count > 0 ? state.Listings[0].NeighborhoodId : "gheorgheni");

        NeighborhoodResponseDto? neighborhood = await tools.GetNeighborhoodInsights(neighborhoodId, cancellationToken);

        if (neighborhood is null)
        {
            return await HandleSearchAndFilterAsync(normalized, state, executedTools, a2uiPayloads, cancellationToken);
        }

        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.GetNeighborhoodInsights,
            JsonSerializer.Serialize(new { neighborhoodId }, _jsonOptions),
            JsonSerializer.Serialize(neighborhood, _jsonOptions)));

        IReadOnlyList<QuickChipItem> chips = DefaultChips(state.Mode);
        a2uiPayloads.Add(new { type = "QuickChips", chips });

        string reply = $"**{neighborhood.Name}** ({neighborhood.City}): medie chirie **{neighborhood.AvgRentPerSqm:0.##} EUR/mp**, medie vânzare **{neighborhood.AvgBuyPerSqm:0} EUR/mp**. " +
                       $"Liniște **{neighborhood.QuietnessScore}/10**, Transport **{neighborhood.TransitScore}/10**, Potențial dezvoltare **{neighborhood.DevelopmentPotentialScore}/10**. " +
                       $"Proiecte viitoare: {string.Join("; ", neighborhood.UpcomingProjects)}.";

        return new AgentTurnResult(
            reply,
            state with { QuickChips = chips },
            executedTools,
            a2uiPayloads,
            null);
    }

    private async Task<AgentTurnResult> HandleComparisonAsync(
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        List<string> ids = state.ComparisonIds.Count >= 2
            ? [.. state.ComparisonIds.Take(3)]
            : state.FavoriteIds.Count >= 2
                ? [.. state.FavoriteIds.Take(3)]
                : [.. state.Listings.Take(2).Select(p => p.Id)];

        if (ids.Count < 2)
        {
            return new AgentTurnResult(
                "Selectează cel puțin 2 apartamente (sau adaugă-le la favorite) ca să le pot compara obiectiv.",
                state,
                executedTools,
                a2uiPayloads,
                null);
        }

        PropertyComparisonResponseDto? comparison = await tools.CompareProperties(ids, cancellationToken);

        if (comparison is null)
        {
            return new AgentTurnResult("Nu am putut construi comparația pentru proprietățile selectate.", state, executedTools, a2uiPayloads, null);
        }

        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.CompareProperties,
            JsonSerializer.Serialize(new { propertyIds = ids }, _jsonOptions),
            JsonSerializer.Serialize(new { count = comparison.Items.Count, comparison.BestValuePropertyId }, _jsonOptions)));

        a2uiPayloads.Add(new { type = "PropertyComparator", comparison });

        IReadOnlyList<QuickChipItem> chips =
        [
            new("chip-book-best", "Programează la cel mai avantajos", "Programează vizionare pentru cel mai avantajos apartament", "calendar"),
            new("chip-back-grid", "Înapoi la listă", "Arată toate apartamentele cozy", "grid"),
        ];
        a2uiPayloads.Add(new { type = "QuickChips", chips });

        AgUiSharedStateItem nextState = state with
        {
            ComparisonIds = ids,
            ActiveView = "compare",
            ActiveComparison = comparison,
            QuickChips = chips,
        };

        return new AgentTurnResult(
            $"Am deschis comparația față în față pentru {comparison.Items.Count} proprietăți. {comparison.Summary}",
            nextState,
            executedTools,
            a2uiPayloads,
            new AgentToolCallRecord(
                CozyNestToolNames.FrontendOpenComparisonView,
                JsonSerializer.Serialize(new { propertyIds = ids }, _jsonOptions),
                "{}"));
    }

    private async Task<AgentTurnResult> HandleViewingBookingAsync(
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        string? targetId = state.SelectedPropertyId
            ?? (state.FavoriteIds.Count > 0 ? state.FavoriteIds[0] : null)
            ?? (state.Listings.Count > 0 ? state.Listings[0].Id : null);

        if (string.IsNullOrWhiteSpace(targetId))
        {
            return new AgentTurnResult("Alege mai întâi un apartament pentru a pregăti programarea vizionării.", state, executedTools, a2uiPayloads, null);
        }

        ViewingBookingDraftItem? draft = await tools.PrepareViewingBooking(targetId, null, cancellationToken);

        if (draft is null)
        {
            return new AgentTurnResult("Nu am găsit proprietatea selectată pentru vizionare.", state, executedTools, a2uiPayloads, null);
        }

        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.PrepareViewingBooking,
            JsonSerializer.Serialize(new { propertyId = targetId }, _jsonOptions),
            JsonSerializer.Serialize(draft, _jsonOptions)));

        a2uiPayloads.Add(new { type = "ViewingConfirmationForm", draft });

        AgUiSharedStateItem nextState = state with
        {
            SelectedPropertyId = targetId,
            PendingViewingDraft = draft,
        };

        string reply = $"Am pregătit cererea de vizionare pentru **{draft.PropertyTitle}**. Verifică data, prețul propus și mesajul către proprietar în cardul de confirmare înainte să o salvăm.";

        return new AgentTurnResult(
            reply,
            nextState,
            executedTools,
            a2uiPayloads,
            new AgentToolCallRecord(
                CozyNestToolNames.FrontendConfirmViewingBooking,
                JsonSerializer.Serialize(draft, _jsonOptions),
                "{}"));
    }

    private static PropertyFilterQuery ParseFiltersFromPrompt(string normalized, AgUiSharedStateItem state)
    {
        string mode = state.Mode;

        if (ContainsAny(normalized, "cumpăr", "cumpar", "achiziț", "achizit", "vânzare", "vanzare", "buy"))
        {
            mode = ListingModes.Buy;
        }
        else if (ContainsAny(normalized, "chirie", "închiri", "inchiri", "rent"))
        {
            mode = ListingModes.Rent;
        }

        decimal? maxPrice = state.Filters.MaxPrice;
        Match budgetMatch = BudgetRegex().Match(normalized);

        if (budgetMatch.Success && decimal.TryParse(budgetMatch.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal parsedBudget))
        {
            maxPrice = parsedBudget < 2000 && string.Equals(mode, ListingModes.Buy, StringComparison.Ordinal)
                ? parsedBudget * 1000m
                : parsedBudget;
        }

        int? rooms = state.Filters.Rooms;
        Match roomsMatch = RoomsRegex().Match(normalized);

        if (roomsMatch.Success && int.TryParse(roomsMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedRooms))
        {
            rooms = parsedRooms;
        }
        else if (normalized.Contains("garsonier") || normalized.Contains("studio"))
        {
            rooms = 1;
        }

        string? neighborhoodId = ResolveNeighborhoodId(normalized) ?? state.Filters.NeighborhoodId;
        bool petFriendly = state.Filters.PetFriendly || ContainsAny(normalized, "pet", "animal", "câine", "pisic");
        bool centralHeatingOnly = state.Filters.CentralHeatingOnly || ContainsAny(normalized, "centrală", "centrala", "încălzire proprie");
        bool workFromHomeReady = state.Filters.WorkFromHomeReady || ContainsAny(normalized, "birou", "wfh", "work-from-home", "remote", "acasă");

        List<string> vibeTags = state.Filters.VibeTags is null ? [] : [.. state.Filters.VibeTags];

        if (ContainsAny(normalized, "cozy", "cald", "primitor", "fără mobilă de bunică", "fara mobila de bunica", "scandinav"))
        {
            if (!vibeTags.Contains("cozy", StringComparer.OrdinalIgnoreCase))
            {
                vibeTags.Add("cozy");
            }
        }

        if (ContainsAny(normalized, "luminos", "lumină", "soare"))
        {
            if (!vibeTags.Contains("bright", StringComparer.OrdinalIgnoreCase))
            {
                vibeTags.Add("bright");
            }
        }

        if (ContainsAny(normalized, "liniștit", "linistit", "quiet"))
        {
            if (!vibeTags.Contains("quiet", StringComparer.OrdinalIgnoreCase))
            {
                vibeTags.Add("quiet");
            }
        }

        return new PropertyFilterQuery(
            Mode: mode,
            MaxPrice: maxPrice,
            MinSqm: state.Filters.MinSqm,
            Rooms: rooms,
            NeighborhoodId: neighborhoodId,
            VibeTags: vibeTags,
            PetFriendly: petFriendly,
            CentralHeatingOnly: centralHeatingOnly,
            WorkFromHomeReady: workFromHomeReady,
            ExcludeIds: state.RejectedIds,
            SearchQuery: null);
    }

    private static string? ResolveNeighborhoodId(string normalized)
    {
        if (normalized.Contains("gheorgheni"))
        {
            return "gheorgheni";
        }

        if (normalized.Contains("mănăștur") || normalized.Contains("manastur"))
        {
            return "manastur";
        }

        if (normalized.Contains("zorilor"))
        {
            return "zorilor";
        }

        if (normalized.Contains("grigorescu"))
        {
            return "grigorescu";
        }

        if (normalized.Contains("bună ziua") || normalized.Contains("buna ziua"))
        {
            return "buna-ziua";
        }

        if (normalized.Contains("centru"))
        {
            return "centru";
        }

        if (normalized.Contains("mărăști") || normalized.Contains("marasti"))
        {
            return "marasti";
        }

        return null;
    }

    private static string ExtractLatestUserPrompt(IReadOnlyList<AgUiMessageItem>? messages)
    {
        if (messages is null || messages.Count == 0)
        {
            return "Caută apartamente cozy în Cluj-Napoca";
        }

        for (int index = messages.Count - 1; index >= 0; index--)
        {
            AgUiMessageItem msg = messages[index];

            if (!string.Equals(msg.Role, "user", StringComparison.OrdinalIgnoreCase) || msg.Content is null)
            {
                continue;
            }

            if (msg.Content.Value.ValueKind == JsonValueKind.String)
            {
                return msg.Content.Value.GetString() ?? string.Empty;
            }

            if (msg.Content.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement part in msg.Content.Value.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out JsonElement textProp) && textProp.ValueKind == JsonValueKind.String)
                    {
                        return textProp.GetString() ?? string.Empty;
                    }
                }
            }
        }

        return "Caută apartamente cozy în Cluj-Napoca";
    }

    private static (string? ImageDataUrl, IReadOnlyList<string> Hints) ExtractInspirationAttachment(JsonElement? forwardedProps)
    {
        if (forwardedProps is not { ValueKind: JsonValueKind.Object } props)
        {
            return (null, []);
        }

        string? imageDataUrl = props.TryGetProperty("inspirationImage", out JsonElement imageEl) && imageEl.ValueKind == JsonValueKind.String
            ? imageEl.GetString()
            : null;

        List<string> hints = [];

        if (props.TryGetProperty("inspirationVibeHints", out JsonElement hintsEl) && hintsEl.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in hintsEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { } hint && !string.IsNullOrWhiteSpace(hint))
                {
                    hints.Add(hint);
                }
            }
        }

        return (imageDataUrl, hints);
    }

    private static IReadOnlyList<QuickChipItem> DefaultChips(string mode) =>
    [
        new("chip-central", "Doar centrală proprie", "Filtrează doar apartamente cu centrală proprie", "flame"),
        new("chip-quiet", "Liniște vs. Centru", "Caută apartament cozy liniștit în Grigorescu sau Gheorgheni", "sparkles"),
        new("chip-wfh", "Birou Work-from-Home", "Vreau apartament pregătit pentru work-from-home", "laptop"),
        new("chip-pet", "Pet-friendly", "Arată doar opțiuni pet-friendly", "heart"),
        new("chip-price", string.Equals(mode, ListingModes.Rent, StringComparison.Ordinal) ? "Analiză preț & iarnă" : "Analiză preț & renovare", "Analizează prețul corect și costurile reale", "scale"),
    ];

    private static bool ContainsAny(string text, params string[] terms) =>
        terms.Any(term => text.Contains(term, StringComparison.OrdinalIgnoreCase));

    private static IEnumerable<string> ChunkReply(string reply)
    {
        const int chunkSize = 48;

        for (int index = 0; index < reply.Length; index += chunkSize)
        {
            yield return reply.Substring(index, Math.Min(chunkSize, reply.Length - index));
        }
    }

    [GeneratedRegex(@"(?:sub|pana la|până la|maxim|max|buget)\s*(\d+(?:\.\d+)?)", RegexOptions.CultureInvariant)]
    private static partial Regex BudgetRegex();

    [GeneratedRegex(@"(\d)\s*camer", RegexOptions.CultureInvariant)]
    private static partial Regex RoomsRegex();
}
