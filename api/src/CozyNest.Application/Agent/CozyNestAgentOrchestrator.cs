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
    IAgentLlmClient llmClient,
    ILogger<CozyNestAgentOrchestrator> logger,
    IPropertyImageMatcher? imageMatcher = null) : ICozyNestAgentOrchestrator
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

        if (IsTrailingToolMessage(input.Messages))
        {
            yield return new AgUiStreamEvent("STEP_FINISHED", StepName: "Evaluare imobiliară & calcule deterministe");
            yield return new AgUiStreamEvent("RUN_FINISHED", ThreadId: threadId, RunId: runId, Outcome: new AgUiRunFinishedOutcome("success"));
            yield break;
        }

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
        else
        {
            turnResult = SanitizeTurnResult(turnResult, currentState.RejectedIds);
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
        yield return new AgUiStreamEvent("RUN_FINISHED", ThreadId: threadId, RunId: runId, Outcome: new AgUiRunFinishedOutcome("success"));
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
                QuickChips: DefaultChips(ListingModes.All),
                ActiveAnalysis: null,
                ActiveComparison: null,
                HighlightedRedFlagPropertyId: null);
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
            QuickChips = quickChips,
            ActiveAnalysis = activeAnalysis,
            ActiveComparison = activeComparison,
            HighlightedRedFlagPropertyId = highlightedRedFlagId,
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
            return await HandleInspirationSearchAsync(normalized, imageDataUrl, imageHints, state, executedTools, a2uiPayloads, cancellationToken);
        }

        if (ContainsAny(normalized, "compar", "versus", "vs", "diferenț"))
        {
            return await HandleComparisonAsync(state, executedTools, a2uiPayloads, cancellationToken);
        }

        bool hasSearchIntent = ContainsAny(
            normalized,
            "apartament", "garsonier", "studio", "camer", "proprietat", "locuinț", "locuint", "ofert",
            "casă", "casa", "buget", "chirie", "închiri", "inchiri",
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
        string normalized,
        string? imageDataUrl,
        IReadOnlyList<string> imageHints,
        AgUiSharedStateItem state,
        List<AgentToolCallRecord> executedTools,
        List<object> a2uiPayloads,
        CancellationToken cancellationToken)
    {
        List<string> extractedVibes = imageHints.Count > 0
            ? [.. imageHints]
            : ["cozy", "scandinavian", "bright"];

        int? requestedLimit = PromptLimitParser.TryExtractRequestedCount(normalized);
        int cardLimit = Math.Clamp(requestedLimit ?? PromptLimitParser.DefaultCardLimit, 1, PromptLimitParser.MaxRequestedLimit);

        PropertyFilterQuery nextFilters = state.Filters with
        {
            Mode = state.Mode,
            VibeTags = extractedVibes,
            ExcludeIds = state.RejectedIds,
            Limit = requestedLimit,
        };

        HashSet<string> rejectedSet = state.RejectedIds.ToHashSet(StringComparer.OrdinalIgnoreCase);
        IReadOnlyList<PropertyResponseDto> matches = FilterOutRejected(
            await tools.SearchProperties(nextFilters, cancellationToken),
            rejectedSet);

        if (!string.IsNullOrWhiteSpace(imageDataUrl) && imageMatcher is not null && matches.Count > 0)
        {
            List<string> eligibleIds = [.. matches.Select(p => p.Id)];
            ImageVisualSearchResult visualSearch = await imageMatcher.RankEligiblePropertiesAsync(
                imageDataUrl,
                eligibleIds,
                cancellationToken);

            if (visualSearch.Matches.Count > 0)
            {
                Dictionary<string, ImageVisualMatch> visualById = visualSearch.Matches
                    .ToDictionary(m => m.PropertyId, StringComparer.OrdinalIgnoreCase);

                matches =
                [
                    .. matches
                        .OrderByDescending(p => visualById.TryGetValue(p.Id, out ImageVisualMatch? m) && m.IsExactMatch)
                        .ThenByDescending(p => visualById.TryGetValue(p.Id, out ImageVisualMatch? m) ? m.SimilarityPercent : 0)
                        .ThenByDescending(p => p.VibeMatchPercent),
                ];
            }
        }

        executedTools.Add(new AgentToolCallRecord(
            CozyNestToolNames.SearchProperties,
            JsonSerializer.Serialize(nextFilters, _jsonOptions),
            JsonSerializer.Serialize(new { count = matches.Count, extractedVibes }, _jsonOptions)));

        IReadOnlyList<QuickChipItem> chips = CozyNestQuickChips.ForInspiration();

        string reply;

        if (matches.Count > 0)
        {
            string heading = $"Inspirat din poza ta ({string.Join(", ", extractedVibes)})";
            a2uiPayloads.Add(InlinePropertyCardMapper.BuildCardPayload(matches, heading, cardLimit));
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
            int shownCount = Math.Min(matches.Count, cardLimit);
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

        IReadOnlyList<QuickChipItem> chips = CozyNestQuickChips.ForSearch(nextMode);
        int cardLimit = Math.Clamp(nextFilters.Limit ?? PromptLimitParser.DefaultCardLimit, 1, PromptLimitParser.MaxRequestedLimit);
        string reply;

        if (matches.Count > 0)
        {
            string heading = !string.IsNullOrWhiteSpace(nextFilters.NeighborhoodId)
                ? $"Recomandări în {matches[0].NeighborhoodName}"
                : $"Top {Math.Min(matches.Count, cardLimit)} opțiuni potrivite";

            a2uiPayloads.Add(InlinePropertyCardMapper.BuildCardPayload(matches, heading, cardLimit));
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
            int shownCount = Math.Min(matches.Count, cardLimit);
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

        IReadOnlyList<QuickChipItem> chips = CozyNestQuickChips.ForAnalysis(analysis.Neighborhood.Name);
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

        IReadOnlyList<QuickChipItem> compareChips = CozyNestQuickChips.ForComparison();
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
            || currentFilters.BathroomWindowOnly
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
            bool isBuy = string.Equals(currentFilters.Mode, ListingModes.Buy, StringComparison.OrdinalIgnoreCase);
            QuickChipItem realisticBudgetChip = isBuy
                ? new("chip-compromise-realistic-budget", "Buget până la 150.000 €", "Caută apartamente de vânzare până la 150000 EUR", "sliders")
                : new("chip-compromise-realistic-budget", "Buget până la 500 €", "Caută apartamente de închiriat până la 500 EUR", "sliders");

            return (
                "Compromis recomandat: crește bugetul spre pragul realist al pieței sau resetează filtrele manuale pentru a debloca variante disponibile.",
                [
                    realisticBudgetChip,
                    new("chip-reset-filters", "Resetează filtrele", "Resetează filtrele și arată toate apartamentele", "sparkles"),
                ]);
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

        bool explicitAllMode = ContainsAny(normalized, "toate", "oricare", "ambele", "atât chirie", "atat chirie");

        if (explicitAllMode)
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
        decimal? parsedBudget = TryExtractBudget(normalized);

        if (parsedBudget is > 0)
        {
            if (string.Equals(mode, ListingModes.All, StringComparison.Ordinal) && !explicitAllMode)
            {
                mode = parsedBudget.Value <= 5000m ? ListingModes.Rent : ListingModes.Buy;
            }

            maxPrice = parsedBudget.Value < 2000m && string.Equals(mode, ListingModes.Buy, StringComparison.Ordinal)
                ? parsedBudget.Value * 1000m
                : parsedBudget.Value;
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
        bool bathroomWindowOnly = state.Filters.BathroomWindowOnly
            || (ContainsAny(normalized, "geam la baie", "baie cu geam", "aerisire naturală la baie", "aerisire naturala la baie")
                && !ContainsAny(normalized, "fără geam", "fara geam"));

        int? limit = PromptLimitParser.TryExtractRequestedCount(normalized);

        string? sortBy = state.Filters.SortBy;

        if (ContainsAny(normalized, "descresc", "cel mai scump", "cele mai scumpe", "pret mare", "preț mare"))
        {
            sortBy = "price_desc";
        }
        else if (ContainsAny(normalized, "cresc", "cel mai ieftin", "cele mai ieftine", "pret mic", "preț mic"))
        {
            sortBy = "price_asc";
        }
        else if (ContainsAny(normalized, "cele mai mari", "cel mai mare", "suprafață mare", "suprafata mare"))
        {
            sortBy = "sqm_desc";
        }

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
            SearchQuery: searchQuery,
            BathroomWindowOnly: bathroomWindowOnly,
            Limit: limit,
            SortBy: sortBy);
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

        if (filters.BathroomWindowOnly)
        {
            parts.Add("geam la baie");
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

    private static bool IsTrailingToolMessage(IReadOnlyList<AgUiMessageItem>? messages) =>
        messages is { Count: > 0 } &&
        string.Equals(messages[^1].Role, "tool", StringComparison.OrdinalIgnoreCase);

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
        CozyNestQuickChips.ForSearch(mode);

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

    private static decimal? TryExtractBudget(string normalized)
    {
        Match budgetMatch = BudgetRegex().Match(normalized);

        if (budgetMatch.Success && decimal.TryParse(budgetMatch.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal keywordBudget))
        {
            return keywordBudget;
        }

        Match currencyMatch = CurrencyAmountRegex().Match(normalized);

        if (currencyMatch.Success && decimal.TryParse(currencyMatch.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal currencyBudget))
        {
            return currencyBudget;
        }

        return null;
    }

    [GeneratedRegex(@"(?:sub|pana la|până la|maxim|max|buget)\s*(\d+(?:\.\d+)?)", RegexOptions.CultureInvariant)]
    private static partial Regex BudgetRegex();

    [GeneratedRegex(@"(\d+(?:\.\d+)?)\s*(?:eur|euro|€)", RegexOptions.CultureInvariant)]
    private static partial Regex CurrencyAmountRegex();

    [GeneratedRegex(@"(\d)\s*camer", RegexOptions.CultureInvariant)]
    private static partial Regex RoomsRegex();
}
