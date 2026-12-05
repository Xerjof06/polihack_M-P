using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;

using CozyNest.Application.Errors;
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
        JsonElement baselineStateElement = input.State is { ValueKind: JsonValueKind.Object } providedState
            ? providedState
            : JsonSerializer.SerializeToElement(currentState, _jsonOptions);
        string userPrompt = ExtractLatestUserPrompt(input.Messages);
        (string? imageDataUrl, IReadOnlyList<string> imageHints) = ExtractInspirationAttachment(input.ForwardedProps);

        yield return new AgUiStreamEvent("STEP_FINISHED", StepName: "Sincronizare context CozyNest");
        yield return new AgUiStreamEvent("STEP_STARTED", StepName: "Evaluare imobiliară & calcule deterministe");

        AgentTurnResult? turnResult = await TryHandleViewingDecisionAsync(input, userPrompt, currentState, cancellationToken);

        if (turnResult is null)
        {
            turnResult = await llmClient.CompleteTurnAsync(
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
            else
            {
                turnResult = SanitizeTurnResult(turnResult, currentState.RejectedIds);
            }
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

        if (turnResult.FrontendActionToTrigger is { } frontendAction)
        {
            string clientCallId = $"client-{Guid.NewGuid():N}";
            yield return new AgUiStreamEvent("TOOL_CALL_START", ToolCallId: clientCallId, ToolCallName: frontendAction.ToolName, ParentMessageId: assistantMessageId);
            yield return new AgUiStreamEvent("TOOL_CALL_ARGS", ToolCallId: clientCallId, Delta: frontendAction.ArgumentsJson);
            yield return new AgUiStreamEvent("TOOL_CALL_END", ToolCallId: clientCallId);
        }

        JsonElement nextStateElement = JsonSerializer.SerializeToElement(turnResult.UpdatedState, _jsonOptions);
        IReadOnlyList<JsonPatchOperationItem> deltaOps = JsonPatchStateDiffer.ComputePatch(baselineStateElement, nextStateElement);

        if (input.State is not { ValueKind: JsonValueKind.Object })
        {
            yield return new AgUiStreamEvent("STATE_SNAPSHOT", Snapshot: turnResult.UpdatedState);

            if (deltaOps.Count > 0)
            {
                yield return new AgUiStreamEvent("STATE_DELTA", Delta: deltaOps);
            }
        }
        else
        {
            if (deltaOps.Count > 0)
            {
                yield return new AgUiStreamEvent("STATE_DELTA", Delta: deltaOps);
            }

            yield return new AgUiStreamEvent("STATE_SNAPSHOT", Snapshot: turnResult.UpdatedState);
        }

        foreach (object payload in turnResult.A2UiPayloads)
        {
            yield return new AgUiStreamEvent("CUSTOM", Name: "a2ui", Value: payload);
        }

        yield return new AgUiStreamEvent("TEXT_MESSAGE_START", MessageId: assistantMessageId, Role: "assistant");

        foreach (string chunk in ChunkReply(turnResult.AssistantReply))
        {
            yield return new AgUiStreamEvent("TEXT_MESSAGE_CONTENT", MessageId: assistantMessageId, Delta: chunk);
        }

        yield return new AgUiStreamEvent("TEXT_MESSAGE_END", MessageId: assistantMessageId);

        if (turnResult.InterruptDraft is { } interruptDraft)
        {
            string interruptId = $"int-{Guid.NewGuid():N}";
            logger.ViewingInterruptEmitted(interruptDraft.PropertyId);

            yield return new AgUiStreamEvent(
                "INTERRUPT",
                Id: interruptId,
                Reason: "human_approval",
                Payload: interruptDraft);

            yield return new AgUiStreamEvent(
                "RUN_FINISHED",
                ThreadId: threadId,
                RunId: runId,
                Outcome: "interrupt",
                Interrupt: new { id = interruptId, reason = "human_approval", payload = interruptDraft });

            yield break;
        }

        yield return new AgUiStreamEvent("RUN_FINISHED", ThreadId: threadId, RunId: runId, Outcome: "success");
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

        if (parsed is null)
        {
            var defaultFilters = new PropertyFilterQuery(Mode: ListingModes.All);
            IReadOnlyList<PropertyResponseDto> initialListings = await tools.SearchProperties(defaultFilters, cancellationToken);

            logger.HydratedSharedState(ListingModes.All, initialListings.Count, 0);

            return new AgUiSharedStateItem(
                Mode: ListingModes.All,
                Filters: defaultFilters,
                Listings: initialListings,
                FavoriteIds: [],
                RejectedIds: [],
                SelectedPropertyId: null,
                ComparisonIds: [],
                ActiveView: "grid",
                ScheduledViewings: viewings,
                QuickChips: DefaultChips(ListingModes.All),
                ActiveAnalysis: null,
                ActiveComparison: null,
                HighlightedRedFlagPropertyId: null,
                PendingViewingDraft: null);
        }

        IReadOnlyList<string> rejectedIds = MergeIds(parsed.RejectedIds, parsed.Filters?.ExcludeIds);
        HashSet<string> rejectedSet = rejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<string> favoriteIds = ExcludeRejected(parsed.FavoriteIds, rejectedSet);
        IReadOnlyList<string> comparisonIds = ExcludeRejected(parsed.ComparisonIds, rejectedSet);
        string effectiveMode = ResolveEffectiveWorkspaceMode(parsed.Mode, parsed.Filters?.Mode);

        PropertyFilterQuery effectiveFilters = (parsed.Filters ?? new PropertyFilterQuery(Mode: effectiveMode)) with
        {
            Mode = effectiveMode,
            ExcludeIds = rejectedIds,
        };

        IReadOnlyList<PropertyResponseDto> syncedListings = FilterOutRejected(
            await tools.SearchProperties(effectiveFilters, cancellationToken),
            rejectedSet);

        string? selectedPropertyId = !string.IsNullOrWhiteSpace(parsed.SelectedPropertyId)
            && !rejectedSet.Contains(parsed.SelectedPropertyId)
            ? parsed.SelectedPropertyId
            : null;

        string? highlightedRedFlagId = !string.IsNullOrWhiteSpace(parsed.HighlightedRedFlagPropertyId)
            && !rejectedSet.Contains(parsed.HighlightedRedFlagPropertyId)
            ? parsed.HighlightedRedFlagPropertyId
            : null;

        PropertyAnalysisResponseDto? activeAnalysis = parsed.ActiveAnalysis is not null
            && !rejectedSet.Contains(parsed.ActiveAnalysis.Property.Id)
            ? parsed.ActiveAnalysis
            : null;

        PropertyComparisonResponseDto? activeComparison = parsed.ActiveComparison is not null
            && !parsed.ActiveComparison.Items.Any(item => rejectedSet.Contains(item.Property.Id))
            ? parsed.ActiveComparison
            : null;

        ViewingBookingDraftItem? pendingDraft = parsed.PendingViewingDraft is not null
            && !rejectedSet.Contains(parsed.PendingViewingDraft.PropertyId)
            ? parsed.PendingViewingDraft
            : null;

        string activeView = string.IsNullOrWhiteSpace(parsed.ActiveView) ? "grid" : parsed.ActiveView;

        if ((string.Equals(activeView, "detail", StringComparison.OrdinalIgnoreCase) && selectedPropertyId is null)
            || (string.Equals(activeView, "compare", StringComparison.OrdinalIgnoreCase) && comparisonIds.Count < 2 && activeComparison is null))
        {
            activeView = "grid";
        }

        IReadOnlyList<QuickChipItem> quickChips = parsed.QuickChips is { Count: > 0 }
            ? parsed.QuickChips
            : DefaultChips(effectiveMode);

        logger.HydratedSharedState(effectiveMode, syncedListings.Count, rejectedIds.Count);

        return parsed with
        {
            Mode = effectiveMode,
            Filters = effectiveFilters,
            Listings = syncedListings,
            FavoriteIds = favoriteIds,
            RejectedIds = rejectedIds,
            SelectedPropertyId = selectedPropertyId,
            ComparisonIds = comparisonIds,
            ActiveView = activeView,
            ScheduledViewings = viewings,
            QuickChips = quickChips,
            ActiveAnalysis = activeAnalysis,
            ActiveComparison = activeComparison,
            HighlightedRedFlagPropertyId = highlightedRedFlagId,
            PendingViewingDraft = pendingDraft,
        };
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

        bool hasSearchIntent = ContainsAny(
            normalized,
            "apartament", "garsonier", "studio", "camer", "buget", "chirie", "închiri", "inchiri",
            "cumpăr", "cumpar", "vânzare", "vanzare", "mobilat", "modern", "cozy", "central",
            "pet", "birou", "wfh", "toate", "reseteaz", "reset", "compromis");

        bool hasNeighborhoodInfoIntent = ContainsAny(
            normalized,
            "potențial", "potential", "proiecte", "metrou", "despre cartier", "cum e cartier", "scor", "informații cartier");

        if (hasNeighborhoodInfoIntent || (!hasSearchIntent && ContainsAny(normalized, "cartier", "zonă", "zona")))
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

        HashSet<string> rejectedSet = state.RejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<PropertyResponseDto> matches = FilterOutRejected(
            await tools.SearchProperties(nextFilters, cancellationToken),
            rejectedSet);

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

        string reply;

        if (matches.Count > 0)
        {
            a2uiPayloads.Add(new
            {
                type = "PropertyRecommendations",
                items = InlinePropertyCardMapper.BuildTopCards(matches, 3),
            });
        }

        if (matches.Count <= 1)
        {
            (string guidance, IReadOnlyList<QuickChipItem> compromiseChips) = await BuildCompromiseGuidanceAsync(
                nextFilters,
                matches,
                state.RejectedIds,
                executedTools,
                cancellationToken);

            if (compromiseChips.Count > 0)
            {
                chips = compromiseChips;
            }

            reply = matches.Count == 1
                ? $"Pe acest stil am găsit **1 apartament**: **{matches[0].Title}** ({matches[0].Price:0} EUR). {guidance}"
                : $"Din poza de inspirație nu a rămas nicio opțiune pe filtrele curente. {guidance}";
        }
        else
        {
            int shownCount = Math.Min(matches.Count, 3);
            reply = $"Am selectat **{shownCount} locuințe** pe stilul **{string.Join(", ", extractedVibes)}** ({matches.Count} total):";
        }

        a2uiPayloads.Add(new { type = "QuickChips", chips });

        AgUiSharedStateItem nextState = state with
        {
            Filters = nextFilters,
            Listings = matches,
            ActiveView = "grid",
            QuickChips = chips,
        };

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
        string nextMode = NormalizeMode(nextFilters.Mode ?? state.Mode);

        HashSet<string> rejectedSet = state.RejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<PropertyResponseDto> matches = FilterOutRejected(
            await tools.SearchProperties(nextFilters, cancellationToken),
            rejectedSet);

        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.SearchProperties,
            JsonSerializer.Serialize(nextFilters, _jsonOptions),
            JsonSerializer.Serialize(new { count = matches.Count }, _jsonOptions)));

        IReadOnlyList<QuickChipItem> chips = DefaultChips(nextMode);
        string modeLabel = ResolveModeLabel(nextMode);
        string reply;

        if (matches.Count > 0)
        {
            a2uiPayloads.Add(new
            {
                type = "PropertyRecommendations",
                items = InlinePropertyCardMapper.BuildTopCards(matches, 3),
            });
        }

        if (matches.Count <= 1)
        {
            (string guidance, IReadOnlyList<QuickChipItem> compromiseChips) = await BuildCompromiseGuidanceAsync(
                nextFilters,
                matches,
                state.RejectedIds,
                executedTools,
                cancellationToken);

            if (compromiseChips.Count > 0)
            {
                chips = compromiseChips;
            }

            string filterSummary = DescribeActiveFilters(nextFilters, state.RejectedIds.Count);

            reply = matches.Count == 1
                ? $"Pe filtrele curente ({filterSummary}) am **1 opțiune**: **{matches[0].Title}** ({matches[0].Price:0} EUR). {guidance}"
                : $"0 rezultate pe filtrele curente ({filterSummary}). {guidance}";
        }
        else
        {
            int shownCount = Math.Min(matches.Count, 3);
            string areaNote = !string.IsNullOrWhiteSpace(nextFilters.NeighborhoodId)
                ? $" în **{matches[0].NeighborhoodName}**"
                : string.Empty;

            reply = $"Am selectat **{shownCount} apartamente** potrivite{areaNote} ({matches.Count} total):";
        }

        a2uiPayloads.Add(new { type = "QuickChips", chips });

        AgUiSharedStateItem nextState = state with
        {
            Mode = nextMode,
            Filters = nextFilters,
            Listings = matches,
            ActiveView = "grid",
            QuickChips = chips,
        };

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
        HashSet<string> rejectedSet = state.RejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

        string? targetId = SelectFirstNonRejectedId(
            rejectedSet,
            state.SelectedPropertyId,
            state.FavoriteIds,
            state.Listings);

        if (string.IsNullOrWhiteSpace(targetId))
        {
            return await HandleSearchAndFilterAsync(string.Empty, state, executedTools, a2uiPayloads, cancellationToken);
        }

        PropertyAnalysisResponseDto? analysis = await tools.AnalyzePropertyPricing(targetId, cancellationToken);

        if (analysis is null)
        {
            return await HandleSearchAndFilterAsync(string.Empty, state, executedTools, a2uiPayloads, cancellationToken);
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
        HashSet<string> rejectedSet = state.RejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<string> comparisonCandidates = [.. state.ComparisonIds.Where(id => !rejectedSet.Contains(id)).Take(3)];
        List<string> favoriteCandidates = [.. state.FavoriteIds.Where(id => !rejectedSet.Contains(id)).Take(3)];
        List<string> listingCandidates = [.. state.Listings.Where(p => !rejectedSet.Contains(p.Id)).Take(2).Select(p => p.Id)];

        List<string> ids = comparisonCandidates.Count >= 2
            ? comparisonCandidates
            : favoriteCandidates.Count >= 2
                ? favoriteCandidates
                : listingCandidates;

        if (ids.Count < 2)
        {
            List<PropertyResponseDto> remainingListings = [.. state.Listings.Where(p => !rejectedSet.Contains(p.Id))];

            if (remainingListings.Count <= 1)
            {
                (string guidance, IReadOnlyList<QuickChipItem> compromiseChips) = await BuildCompromiseGuidanceAsync(
                    state.Filters,
                    remainingListings,
                    state.RejectedIds,
                    executedTools,
                    cancellationToken);

                IReadOnlyList<QuickChipItem> chips = compromiseChips.Count > 0
                    ? compromiseChips
                    : state.QuickChips;

                a2uiPayloads.Add(new { type = "QuickChips", chips });

                return new AgentTurnResult(
                    $"Pentru comparație am nevoie de cel puțin 2 apartamente, dar filtrele și excluderile curente lasă doar **{remainingListings.Count}**. {guidance}",
                    state with { QuickChips = chips },
                    executedTools,
                    a2uiPayloads,
                    null);
            }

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

        IReadOnlyList<QuickChipItem> compareChips =
        [
            new("chip-book-best", "Programează la cel mai avantajos", "Programează vizionare pentru cel mai avantajos apartament", "calendar"),
            new("chip-back-grid", "Înapoi la listă", "Arată toate apartamentele cozy", "grid"),
        ];
        a2uiPayloads.Add(new { type = "QuickChips", chips = compareChips });

        AgUiSharedStateItem nextState = state with
        {
            ComparisonIds = ids,
            ActiveView = "compare",
            ActiveComparison = comparison,
            QuickChips = compareChips,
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
        HashSet<string> rejectedSet = state.RejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

        string? targetId = SelectFirstNonRejectedId(
            rejectedSet,
            state.SelectedPropertyId,
            state.FavoriteIds,
            state.Listings);

        if (string.IsNullOrWhiteSpace(targetId))
        {
            return await HandleSearchAndFilterAsync(string.Empty, state, executedTools, a2uiPayloads, cancellationToken);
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

        string reply = $"Am pregătit cererea pentru **{draft.PropertyTitle}**. Confirmă sau ajustează detaliile înainte de salvare.";

        return new AgentTurnResult(
            reply,
            nextState,
            executedTools,
            a2uiPayloads,
            new AgentToolCallRecord(
                CozyNestToolNames.FrontendConfirmViewingBooking,
                JsonSerializer.Serialize(draft, _jsonOptions),
                "{}"),
            InterruptDraft: draft);
    }

    private async Task<AgentTurnResult?> TryHandleViewingDecisionAsync(
        AgUiRunInputDto input,
        string userPrompt,
        AgUiSharedStateItem state,
        CancellationToken cancellationToken)
    {
        (bool HasDecision, bool Approved, string? PropertyId, DateTimeOffset? ProposedDateTime, decimal? ProposedPrice, string? MessageToOwner, string? UserId) decision =
            ExtractViewingDecision(input, userPrompt, state.PendingViewingDraft);

        if (!decision.HasDecision)
        {
            return null;
        }

        string targetPropertyId = !string.IsNullOrWhiteSpace(decision.PropertyId)
            ? decision.PropertyId
            : state.PendingViewingDraft?.PropertyId ?? state.SelectedPropertyId ?? string.Empty;

        if (!decision.Approved)
        {
            if (!string.IsNullOrWhiteSpace(targetPropertyId))
            {
                logger.ViewingCancelledViaHitl(targetPropertyId);
            }

            IReadOnlyList<QuickChipItem> cancelChips = DefaultChips(state.Mode);
            List<object> cancelPayloads = [new { type = "QuickChips", chips = cancelChips }];

            AgUiSharedStateItem cancelledState = state with
            {
                PendingViewingDraft = null,
                QuickChips = cancelChips,
            };

            return new AgentTurnResult(
                "Am anulat cererea de vizionare înainte de salvare. Spune-mi ce altă locuință vrei să verificăm.",
                cancelledState,
                [],
                cancelPayloads,
                null);
        }

        if (string.IsNullOrWhiteSpace(targetPropertyId))
        {
            return new AgentTurnResult(
                "Nu există un draft activ de vizionare pentru confirmare.",
                state with { PendingViewingDraft = null },
                [],
                [],
                null);
        }

        ViewingBookingDraftItem? draft = state.PendingViewingDraft;
        DateTimeOffset proposedDate = decision.ProposedDateTime
            ?? draft?.ProposedDateTime
            ?? DateTimeOffset.UtcNow.AddDays(1).Date.AddHours(17);

        decimal? proposedPrice = decision.ProposedPrice ?? draft?.SuggestedPrice ?? draft?.ListingPrice;
        string messageToOwner = !string.IsNullOrWhiteSpace(decision.MessageToOwner)
            ? decision.MessageToOwner
            : draft?.MessageToOwner ?? "Bună ziua! Doresc să confirmăm programarea vizionării.";

        string userId = !string.IsNullOrWhiteSpace(decision.UserId) ? decision.UserId : "home-seeker-cluj";

        var createRequest = new CreateViewingRequestDto
        {
            PropertyId = targetPropertyId,
            UserId = userId,
            ProposedDateTime = proposedDate,
            ProposedPrice = proposedPrice,
            MessageToOwner = messageToOwner,
        };

        Outcome<ViewingRequestResponseDto> outcome = await viewingService.Create(createRequest, cancellationToken);

        if (outcome.Refusal is not null)
        {
            return new AgentTurnResult(
                "Nu am putut salva vizionarea — verifică proprietatea și prețul propus.",
                state,
                [],
                [],
                null);
        }

        ViewingRequestResponseDto created = outcome.Value;
        logger.ViewingConfirmedViaHitl(created.Id, created.PropertyId);

        IReadOnlyList<ViewingRequestResponseDto> updatedViewings = await viewingService.GetAll(cancellationToken);
        IReadOnlyList<QuickChipItem> chips = DefaultChips(state.Mode);

        List<AgentToolCallRecord> executedTools =
        [
            new(
                CozyNestToolNames.FrontendConfirmViewingBooking,
                JsonSerializer.Serialize(createRequest, _jsonOptions),
                JsonSerializer.Serialize(created, _jsonOptions)),
        ];

        List<object> payloads = [new { type = "QuickChips", chips }];

        AgUiSharedStateItem nextState = state with
        {
            PendingViewingDraft = null,
            ScheduledViewings = updatedViewings,
            QuickChips = chips,
        };

        string reply = $"Vizionare confirmată pentru **{created.PropertyTitle}** ({created.ProposedDateTime:dd.MM HH:mm}, status: `{created.Status}`).";

        return new AgentTurnResult(reply, nextState, executedTools, payloads, null);
    }

    private static (bool HasDecision, bool Approved, string? PropertyId, DateTimeOffset? ProposedDateTime, decimal? ProposedPrice, string? MessageToOwner, string? UserId) ExtractViewingDecision(
        AgUiRunInputDto input,
        string userPrompt,
        ViewingBookingDraftItem? pendingDraft)
    {
        if (input.ForwardedProps is { ValueKind: JsonValueKind.Object } props
            && props.TryGetProperty("viewingConfirmation", out JsonElement confirmationEl)
            && confirmationEl.ValueKind == JsonValueKind.Object)
        {
            return ParseDecisionObject(confirmationEl);
        }

        if (input.Messages is { Count: > 0 })
        {
            AgUiMessageItem lastMessage = input.Messages[^1];

            if (string.Equals(lastMessage.Role, "tool", StringComparison.OrdinalIgnoreCase)
                && lastMessage.Content is { } toolContent)
            {
                if (toolContent.ValueKind == JsonValueKind.Object && toolContent.TryGetProperty("approved", out _))
                {
                    return ParseDecisionObject(toolContent);
                }

                if (toolContent.ValueKind == JsonValueKind.String && toolContent.GetString() is { } rawJson)
                {
                    try
                    {
                        using JsonDocument doc = JsonDocument.Parse(rawJson);

                        if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("approved", out _))
                        {
                            return ParseDecisionObject(doc.RootElement);
                        }
                    }
                    catch (JsonException)
                    {
                        // Ignore malformed tool payload and continue normal routing.
                    }
                }
            }
        }

        if (pendingDraft is not null)
        {
            string normalized = userPrompt.ToLowerInvariant();

            if (ContainsAny(normalized, "anuleaz", "renunț", "renunt", "nu trimite", "respinge"))
            {
                return (true, false, pendingDraft.PropertyId, null, null, null, null);
            }

            if (ContainsAny(normalized, "confirm", "aprob", "trimite cererea", "de acord", "salvează vizionarea", "salveaza vizionarea"))
            {
                return (true, true, pendingDraft.PropertyId, null, null, null, null);
            }
        }

        return (false, false, null, null, null, null, null);
    }

    private static (bool HasDecision, bool Approved, string? PropertyId, DateTimeOffset? ProposedDateTime, decimal? ProposedPrice, string? MessageToOwner, string? UserId) ParseDecisionObject(JsonElement element)
    {
        bool approved = element.TryGetProperty("approved", out JsonElement approvedEl)
            && approvedEl.ValueKind == JsonValueKind.True;

        string? propertyId = element.TryGetProperty("propertyId", out JsonElement propEl) && propEl.ValueKind == JsonValueKind.String
            ? propEl.GetString()
            : null;

        DateTimeOffset? proposedDateTime = element.TryGetProperty("proposedDateTime", out JsonElement dateEl)
            && dateEl.ValueKind == JsonValueKind.String
            && DateTimeOffset.TryParse(dateEl.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTimeOffset parsedDate)
            ? parsedDate
            : null;

        decimal? proposedPrice = element.TryGetProperty("proposedPrice", out JsonElement priceEl)
            && priceEl.ValueKind == JsonValueKind.Number
            && priceEl.TryGetDecimal(out decimal parsedPrice)
            ? parsedPrice
            : null;

        string? messageToOwner = element.TryGetProperty("messageToOwner", out JsonElement msgEl) && msgEl.ValueKind == JsonValueKind.String
            ? msgEl.GetString()
            : null;

        string? userId = element.TryGetProperty("userId", out JsonElement userEl) && userEl.ValueKind == JsonValueKind.String
            ? userEl.GetString()
            : null;

        return (true, approved, propertyId, proposedDateTime, proposedPrice, messageToOwner, userId);
    }

    private async Task<(string Guidance, IReadOnlyList<QuickChipItem> Chips)> BuildCompromiseGuidanceAsync(
        PropertyFilterQuery currentFilters,
        IReadOnlyList<PropertyResponseDto> currentMatches,
        IReadOnlyList<string> rejectedIds,
        List<AgentToolCallRecord> executedTools,
        CancellationToken cancellationToken)
    {
        HashSet<string> rejectedSet = rejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<string> suggestions = [];
        List<QuickChipItem> chips = [];
        int maxUnlocked = currentMatches.Count;

        if (currentFilters.MaxPrice is > 0)
        {
            decimal relaxedBudget = ComputeRelaxedBudget(currentFilters.MaxPrice.Value, currentFilters.Mode);
            PropertyFilterQuery budgetQuery = currentFilters with
            {
                MaxPrice = relaxedBudget,
                ExcludeIds = rejectedIds,
            };

            IReadOnlyList<PropertyResponseDto> budgetMatches = FilterOutRejected(
                await tools.SearchProperties(budgetQuery, cancellationToken),
                rejectedSet);

            executedTools.Add(new AgentToolCallRecord(
                CozyNestToolNames.SearchProperties,
                JsonSerializer.Serialize(budgetQuery, _jsonOptions),
                JsonSerializer.Serialize(new { compromise = "budget", count = budgetMatches.Count, relaxedBudget }, _jsonOptions)));

            if (budgetMatches.Count > currentMatches.Count)
            {
                maxUnlocked = Math.Max(maxUnlocked, budgetMatches.Count);
                PropertyResponseDto? sample = budgetMatches.FirstOrDefault(p => currentMatches.All(m => !string.Equals(m.Id, p.Id, StringComparison.OrdinalIgnoreCase)))
                    ?? budgetMatches[0];

                suggestions.Add(
                    $"extinde bugetul la **{relaxedBudget:0} EUR** pentru a debloca **{budgetMatches.Count} opțiuni** (ex: **{sample.Title}** în {sample.NeighborhoodName} la {sample.Price:0} EUR)");

                chips.Add(new QuickChipItem(
                    "chip-compromise-budget",
                    $"Buget până la {relaxedBudget:0} EUR",
                    $"Caută cu buget maxim {relaxedBudget:0} EUR",
                    "sliders"));
            }
        }

        if (!string.IsNullOrWhiteSpace(currentFilters.NeighborhoodId)
            || !string.IsNullOrWhiteSpace(currentFilters.SearchQuery))
        {
            PropertyFilterQuery areaQuery = currentFilters with
            {
                NeighborhoodId = null,
                SearchQuery = null,
                ExcludeIds = rejectedIds,
            };

            IReadOnlyList<PropertyResponseDto> areaMatches = FilterOutRejected(
                await tools.SearchProperties(areaQuery, cancellationToken),
                rejectedSet);

            executedTools.Add(new AgentToolCallRecord(
                CozyNestToolNames.SearchProperties,
                JsonSerializer.Serialize(areaQuery, _jsonOptions),
                JsonSerializer.Serialize(new { compromise = "neighborhood", count = areaMatches.Count }, _jsonOptions)));

            if (areaMatches.Count > currentMatches.Count)
            {
                maxUnlocked = Math.Max(maxUnlocked, areaMatches.Count);
                List<string> altNeighborhoods =
                [
                    .. areaMatches
                        .Where(p => currentMatches.All(m => !string.Equals(m.Id, p.Id, StringComparison.OrdinalIgnoreCase)))
                        .Select(p => p.NeighborhoodName)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .Take(3),
                ];

                string zoneNames = altNeighborhoods.Count > 0
                    ? string.Join(", ", altNeighborhoods)
                    : "cartierele învecinate";

                suggestions.Add(
                    $"include zone apropiate precum **{zoneNames}**, ceea ce îți aduce **{areaMatches.Count} opțiuni** potrivite");

                chips.Add(new QuickChipItem(
                    "chip-compromise-area",
                    "Include zone vecine",
                    "Resetează filtrul de cartier și caută în tot Clujul",
                    "map"));
            }
        }

        bool hasStrictFeatureFilter = currentFilters.PetFriendly
            || currentFilters.CentralHeatingOnly
            || currentFilters.WorkFromHomeReady
            || currentFilters.MinSqm is > 0
            || currentFilters.Rooms is > 0
            || currentFilters.VibeTags is { Count: > 0 };

        if (suggestions.Count == 0 && hasStrictFeatureFilter)
        {
            PropertyFilterQuery relaxedFeaturesQuery = new(
                Mode: NormalizeMode(currentFilters.Mode),
                MaxPrice: currentFilters.MaxPrice,
                NeighborhoodId: currentFilters.NeighborhoodId,
                ExcludeIds: rejectedIds);

            IReadOnlyList<PropertyResponseDto> featureMatches = FilterOutRejected(
                await tools.SearchProperties(relaxedFeaturesQuery, cancellationToken),
                rejectedSet);

            executedTools.Add(new AgentToolCallRecord(
                CozyNestToolNames.SearchProperties,
                JsonSerializer.Serialize(relaxedFeaturesQuery, _jsonOptions),
                JsonSerializer.Serialize(new { compromise = "features", count = featureMatches.Count }, _jsonOptions)));

            if (featureMatches.Count > currentMatches.Count)
            {
                maxUnlocked = Math.Max(maxUnlocked, featureMatches.Count);
                suggestions.Add(
                    $"relaxează filtrele stricte de dotări/camere pentru a vedea **{featureMatches.Count} locuințe** disponibile");

                chips.Add(new QuickChipItem(
                    "chip-compromise-features",
                    "Relaxează dotările",
                    "Resetează filtrele și arată toate locuințele potrivite",
                    "sparkles"));
            }
        }

        if (suggestions.Count == 0 && !string.Equals(currentFilters.Mode, ListingModes.All, StringComparison.OrdinalIgnoreCase))
        {
            PropertyFilterQuery allModeQuery = currentFilters with
            {
                Mode = ListingModes.All,
                ExcludeIds = rejectedIds,
            };

            IReadOnlyList<PropertyResponseDto> allModeMatches = FilterOutRejected(
                await tools.SearchProperties(allModeQuery, cancellationToken),
                rejectedSet);

            if (allModeMatches.Count > currentMatches.Count)
            {
                maxUnlocked = Math.Max(maxUnlocked, allModeMatches.Count);
                suggestions.Add(
                    $"comută pe tab-ul **Toate** (chirii + vânzări) pentru **{allModeMatches.Count} opțiuni**");

                chips.Add(new QuickChipItem(
                    "chip-compromise-all",
                    "Vezi toate (Toate)",
                    "Arată toate apartamentele din tab-ul Toate",
                    "grid"));
            }
        }

        logger.CompromiseSuggested(currentMatches.Count, maxUnlocked);

        if (suggestions.Count == 0)
        {
            return (
                "Compromis recomandat: resetează filtrele manuale sau reevaluează lista de apartamente ascunse pentru a debloca mai multe variante.",
                [new QuickChipItem("chip-reset-filters", "Resetează filtrele", "Resetează filtrele și arată toate apartamentele", "sparkles")]);
        }

        string guidance = $"Compromis concret recomandat: poți să {string.Join(" sau să ", suggestions)}.";

        return (guidance, chips);
    }

    private static PropertyFilterQuery ParseFiltersFromPrompt(string normalized, AgUiSharedStateItem state)
    {
        if (ContainsAny(normalized, "reseteaz", "reset", "șterge filtre", "sterge filtre", "fără filtre", "fara filtre"))
        {
            return new PropertyFilterQuery(
                Mode: ListingModes.All,
                ExcludeIds: state.RejectedIds);
        }

        string mode = NormalizeMode(state.Filters.Mode ?? state.Mode);

        if (ContainsAny(normalized, "toate", "oricare", "ambele", "atât chirie", "atat chirie"))
        {
            mode = ListingModes.All;
        }
        else if (ContainsAny(normalized, "cumpăr", "cumpar", "achiziț", "achizit", "vânzare", "vanzare", "buy"))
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

        string? neighborhoodId = ContainsAny(normalized, "tot cluj", "toate cartierele", "orice zon", "alte cartiere")
            ? null
            : ResolveNeighborhoodId(normalized) ?? state.Filters.NeighborhoodId;

        string? searchQuery = ContainsAny(normalized, "tot cluj", "toate cartierele", "orice zon", "alte cartiere")
            ? null
            : state.Filters.SearchQuery;

        bool petFriendly = state.Filters.PetFriendly || ContainsAny(normalized, "pet", "animal", "câine", "pisic");
        bool centralHeatingOnly = state.Filters.CentralHeatingOnly || ContainsAny(normalized, "centrală", "centrala", "încălzire proprie");
        bool workFromHomeReady = state.Filters.WorkFromHomeReady || ContainsAny(normalized, "birou", "wfh", "work-from-home", "remote", "acasă");

        List<string> vibeTags = state.Filters.VibeTags is null ? [] : [.. state.Filters.VibeTags];

        if (ContainsAny(normalized, "cozy", "cald", "primitor", "fără mobilă de bunică", "fara mobila de bunica", "scandinav"))
        {
            AddVibeTagIfMissing(vibeTags, "cozy");
        }

        if (ContainsAny(normalized, "modern", "mobilat modern", "renovat"))
        {
            AddVibeTagIfMissing(vibeTags, "modern");
        }

        if (ContainsAny(normalized, "luminos", "lumină", "soare"))
        {
            AddVibeTagIfMissing(vibeTags, "bright");
        }

        if (ContainsAny(normalized, "liniștit", "linistit", "quiet"))
        {
            AddVibeTagIfMissing(vibeTags, "quiet");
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
            SearchQuery: searchQuery);
    }

    private static AgentTurnResult SanitizeTurnResult(AgentTurnResult result, IReadOnlyList<string> initialRejectedIds)
    {
        AgUiSharedStateItem state = result.UpdatedState;
        IReadOnlyList<string> rejectedIds = MergeIds(initialRejectedIds, state.RejectedIds, state.Filters?.ExcludeIds);
        HashSet<string> rejectedSet = rejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);

        IReadOnlyList<PropertyResponseDto> cleanListings = FilterOutRejected(state.Listings, rejectedSet);
        IReadOnlyList<string> cleanFavorites = ExcludeRejected(state.FavoriteIds, rejectedSet);
        IReadOnlyList<string> cleanComparison = ExcludeRejected(state.ComparisonIds, rejectedSet);

        PropertyFilterQuery cleanFilters = (state.Filters ?? new PropertyFilterQuery(Mode: NormalizeMode(state.Mode))) with
        {
            Mode = NormalizeMode(state.Filters?.Mode ?? state.Mode),
            ExcludeIds = rejectedIds,
        };

        string? selectedId = !string.IsNullOrWhiteSpace(state.SelectedPropertyId) && !rejectedSet.Contains(state.SelectedPropertyId)
            ? state.SelectedPropertyId
            : null;

        string? highlightedRedFlagId = !string.IsNullOrWhiteSpace(state.HighlightedRedFlagPropertyId) && !rejectedSet.Contains(state.HighlightedRedFlagPropertyId)
            ? state.HighlightedRedFlagPropertyId
            : null;

        PropertyAnalysisResponseDto? activeAnalysis = state.ActiveAnalysis is not null && !rejectedSet.Contains(state.ActiveAnalysis.Property.Id)
            ? state.ActiveAnalysis
            : null;

        PropertyComparisonResponseDto? activeComparison = state.ActiveComparison is not null
            && !state.ActiveComparison.Items.Any(item => rejectedSet.Contains(item.Property.Id))
            ? state.ActiveComparison
            : null;

        ViewingBookingDraftItem? pendingDraft = state.PendingViewingDraft is not null && !rejectedSet.Contains(state.PendingViewingDraft.PropertyId)
            ? state.PendingViewingDraft
            : null;

        AgUiSharedStateItem sanitizedState = state with
        {
            Mode = NormalizeMode(state.Mode),
            Filters = cleanFilters,
            Listings = cleanListings,
            FavoriteIds = cleanFavorites,
            RejectedIds = rejectedIds,
            SelectedPropertyId = selectedId,
            ComparisonIds = cleanComparison,
            ActiveAnalysis = activeAnalysis,
            ActiveComparison = activeComparison,
            HighlightedRedFlagPropertyId = highlightedRedFlagId,
            PendingViewingDraft = pendingDraft,
        };

        return result with { UpdatedState = sanitizedState };
    }

    private static string ResolveEffectiveWorkspaceMode(string? stateMode, string? filterMode)
    {
        if (string.IsNullOrWhiteSpace(stateMode))
        {
            return NormalizeMode(filterMode);
        }

        if (string.Equals(stateMode, ListingModes.All, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(filterMode)
            && !string.Equals(filterMode, ListingModes.All, StringComparison.OrdinalIgnoreCase))
        {
            return NormalizeMode(filterMode);
        }

        return NormalizeMode(stateMode);
    }

    private static string NormalizeMode(string? mode)
    {
        if (string.Equals(mode, ListingModes.Rent, StringComparison.OrdinalIgnoreCase))
        {
            return ListingModes.Rent;
        }

        if (string.Equals(mode, ListingModes.Buy, StringComparison.OrdinalIgnoreCase))
        {
            return ListingModes.Buy;
        }

        return ListingModes.All;
    }

    private static string ResolveModeLabel(string mode) =>
        mode switch
        {
            ListingModes.Rent => "de închiriat",
            ListingModes.Buy => "de vânzare",
            _ => "disponibile (chirii și vânzări)",
        };

    private static decimal ComputeRelaxedBudget(decimal currentBudget, string? mode)
    {
        if (string.Equals(mode, ListingModes.Buy, StringComparison.OrdinalIgnoreCase) || currentBudget >= 5000m)
        {
            decimal increasedBuy = Math.Round((currentBudget * 1.15m) / 1000m, 0) * 1000m;

            return increasedBuy > currentBudget ? increasedBuy : currentBudget + 15000m;
        }

        decimal increasedRent = Math.Ceiling((currentBudget * 1.20m) / 50m) * 50m;

        return increasedRent > currentBudget ? increasedRent : currentBudget + 100m;
    }

    private static string DescribeActiveFilters(PropertyFilterQuery filters, int rejectedCount)
    {
        List<string> parts = [];
        string mode = NormalizeMode(filters.Mode);

        if (!string.Equals(mode, ListingModes.All, StringComparison.Ordinal))
        {
            parts.Add(string.Equals(mode, ListingModes.Rent, StringComparison.Ordinal) ? "închiriere" : "cumpărare");
        }

        if (filters.MaxPrice is > 0)
        {
            parts.Add($"buget max {filters.MaxPrice.Value:0} EUR");
        }

        if (filters.Rooms is > 0)
        {
            parts.Add($"{filters.Rooms.Value} camere");
        }

        if (!string.IsNullOrWhiteSpace(filters.NeighborhoodId))
        {
            parts.Add($"cartier {filters.NeighborhoodId}");
        }

        if (!string.IsNullOrWhiteSpace(filters.SearchQuery))
        {
            parts.Add($"căutare „{filters.SearchQuery}”");
        }

        if (filters.CentralHeatingOnly)
        {
            parts.Add("centrală proprie");
        }

        if (filters.PetFriendly)
        {
            parts.Add("pet-friendly");
        }

        if (filters.WorkFromHomeReady)
        {
            parts.Add("work-from-home");
        }

        if (rejectedCount > 0)
        {
            parts.Add($"{rejectedCount} ascunse");
        }

        return parts.Count > 0 ? string.Join(", ", parts) : "filtrele curente";
    }

    private static string? SelectFirstNonRejectedId(
        HashSet<string> rejectedSet,
        string? selectedPropertyId,
        IReadOnlyList<string> favoriteIds,
        IReadOnlyList<PropertyResponseDto> listings)
    {
        if (!string.IsNullOrWhiteSpace(selectedPropertyId) && !rejectedSet.Contains(selectedPropertyId))
        {
            return selectedPropertyId;
        }

        string? favorite = favoriteIds.FirstOrDefault(id => !string.IsNullOrWhiteSpace(id) && !rejectedSet.Contains(id));

        if (!string.IsNullOrWhiteSpace(favorite))
        {
            return favorite;
        }

        return listings.FirstOrDefault(p => !rejectedSet.Contains(p.Id))?.Id;
    }

    private static IReadOnlyList<PropertyResponseDto> FilterOutRejected(
        IReadOnlyList<PropertyResponseDto> listings,
        HashSet<string> rejectedSet)
    {
        if (rejectedSet.Count == 0 || listings.Count == 0)
        {
            return listings;
        }

        return [.. listings.Where(p => !rejectedSet.Contains(p.Id))];
    }

    private static IReadOnlyList<string> ExcludeRejected(
        IReadOnlyList<string>? ids,
        HashSet<string> rejectedSet)
    {
        if (ids is null || ids.Count == 0)
        {
            return [];
        }

        return
        [
            .. ids
                .Where(id => !string.IsNullOrWhiteSpace(id) && !rejectedSet.Contains(id))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static IReadOnlyList<string> MergeIds(params IReadOnlyList<string>?[] sources) =>
        [
            .. sources
                .OfType<IReadOnlyList<string>>()
                .SelectMany(source => source)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];

    private static void AddVibeTagIfMissing(List<string> vibeTags, string tag)
    {
        if (!vibeTags.Contains(tag, StringComparer.OrdinalIgnoreCase))
        {
            vibeTags.Add(tag);
        }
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
        new("chip-pet", "Pet-friendly", "Arată doar opțiuni pet-friendly", "heart"),
        new("chip-budget-600", "Buget max 600 €", "Caută apartament până la 600 EUR", "sliders"),
        new(
            "chip-price",
            string.Equals(mode, ListingModes.Rent, StringComparison.Ordinal)
                ? "Analiză preț & iarnă"
                : string.Equals(mode, ListingModes.Buy, StringComparison.Ordinal)
                    ? "Analiză preț & renovare"
                    : "Analiză preț & cost real",
            "Analizează prețul corect și costurile reale",
            "scale"),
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
