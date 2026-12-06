import type { RunAgentInput } from '@ag-ui/client';
import type { CoreModels } from '@Core/models';
import {
  CnBaseMockAgUiAgent,
  type MockAgUiAgentConfig,
  type MockAgentTurnPlan,
} from '@Core/services/mocks/base-mock-ag-ui.agent';
import {
  DEFAULT_PROPERTY_IMAGE,
  buildMockPropertyAnalysis,
  buildMockPropertyComparison,
  filterMockProperties,
  findMockNeighborhoodById,
  getMockRawProperties,
  normalizeRomanianText,
} from '@Core/services/mocks/mock-dataset.helper';
import {
  type ParsedPreferences,
  mergeParsedPreferences,
  parseRomanianPreferences,
} from '@Core/services/mocks/preference-parser.helper';

const DEFAULT_FILTERS: CoreModels.PropertyFilters = {
  mode: 'all',
  maxPrice: null,
  minSqm: null,
  rooms: null,
  neighborhoodId: null,
  vibeTags: [],
  petFriendly: false,
  centralHeatingOnly: false,
  workFromHomeReady: false,
  excludeIds: [],
  searchQuery: null,
};

interface InspirationReferencePayload {
  readonly imageDataUrl: string;
  readonly vibeHints: readonly string[];
  readonly fileName: string;
}

const VIBE_HINT_LABELS: Readonly<Record<string, string>> = {
  modern: 'modern',
  cozy: 'cald și primitor',
  bright: 'luminos',
  scandinavian: 'scandinav',
  quiet: 'liniștit',
  balcony: 'cu balcon/terasă',
  house: 'casă individuală',
  garden: 'cu curte/grădină',
};

const RELAX_QUICK_CHIPS: readonly CoreModels.QuickChip[] = [
  {
    id: 'chip-relax-budget',
    label: 'Mărește bugetul',
    prompt: 'Mărește bugetul',
    icon: 'sliders',
  },
  {
    id: 'chip-relax-neighborhoods',
    label: 'Caută în toate cartierele',
    prompt: 'Caută în toate cartierele',
    icon: 'map',
  },
  {
    id: 'chip-reset-preferences',
    label: 'Resetează preferințele',
    prompt: 'Resetează preferințele',
    icon: 'rotate-ccw',
  },
];

const DEFAULT_RECOMMENDATION_COUNT = 3;

export class CnMockAgUiAgent extends CnBaseMockAgUiAgent {
  private _chatFilters: CoreModels.PropertyFilters | null = null;
  private _lastChatListings: readonly CoreModels.Property[] = [];

  public constructor(config: MockAgUiAgentConfig = {}) {
    super({
      description: 'CozyNest Cluj-Napoca mock real-estate assistant',
      ...config,
    });
  }

  public override clone(): this {
    return Object.assign(super.clone(), {
      _chatFilters: this._chatFilters,
      _lastChatListings: this._lastChatListings,
    }) as this;
  }

  protected override resolveStepName(input: RunAgentInput): string {
    if (this.extractInspirationReference(input) !== null) {
      return 'Analizez imaginea de referință și caut locuințe similare...';
    }

    const parsed = parseRomanianPreferences(this.extractLatestUserText(input));

    switch (parsed.intent) {
      case 'compare':
        return 'Compar proprietățile selectate...';
      case 'fair_price':
        return 'Calculez prețul corect...';
      case 'reset':
        return 'Resetez preferințele de căutare...';
      case 'error':
      case 'search':
        return 'Analizez preferințele tale...';
    }
  }

  protected override buildTurnPlan(input: RunAgentInput): MockAgentTurnPlan {
    const latestText = this.extractLatestUserText(input);
    const sharedState = this.extractSharedState(input);
    const userMessageCount = input.messages.filter(message => message.role === 'user').length;

    if (userMessageCount <= 1) {
      this._chatFilters = null;
      this._lastChatListings = [];
    }

    const baseFilters = this._chatFilters ?? sharedState.filters ?? DEFAULT_FILTERS;
    const parsed = parseRomanianPreferences(latestText);
    const inspiration = this.extractInspirationReference(input);

    if (parsed.intent === 'error') {
      return {
        kind: 'error',
        code: 'mock-agent-error',
        message: 'Simulare eroare de conexiune cu asistentul CozyNest. Încearcă din nou.',
      };
    }

    if (inspiration !== null) {
      return this.buildInspirationImagePlan(inspiration, baseFilters, parsed);
    }

    if (parsed.intent === 'compare') {
      return this.buildComparePlan(sharedState, baseFilters);
    }

    if (parsed.intent === 'fair_price') {
      return this.buildFairPricePlan(sharedState, baseFilters);
    }

    const mergedFilters = mergeParsedPreferences(baseFilters, parsed);
    this._chatFilters = mergedFilters;

    if (parsed.intent === 'search' && !parsed.hasExplicitCriteria) {
      const questionCard = this.buildNextPreferenceQuestion(mergedFilters);

      return {
        kind: 'success',
        a2uiPayloads: [questionCard],
        assistantText:
          'Te ajut să restrângem rapid căutarea. Alege opțiunea care ți se potrivește:',
      };
    }

    if (
      parsed.intent === 'search' &&
      this.isModeOnlyFollowUp(parsed, baseFilters) &&
      parsed.mode !== 'all'
    ) {
      const listingsForMode = filterMockProperties(mergedFilters);
      this._lastChatListings = listingsForMode;
      const neighborhoodQuestion = this.buildNeighborhoodQuestionCard();

      return {
        kind: 'success',
        stateSnapshot: {
          mode: mergedFilters.mode,
          filters: mergedFilters,
          listings: listingsForMode,
        },
        a2uiPayloads: [neighborhoodQuestion],
        assistantText: `Am setat căutarea pentru ${mergedFilters.mode === 'rent' ? 'închiriere' : 'cumpărare'}. În ce oraș sau cartier preferi să căutăm?`,
      };
    }

    const matched = this.findMatchingProperties(mergedFilters, parsed);
    this._lastChatListings = matched;

    if (matched.length === 0) {
      return {
        kind: 'success',
        stateSnapshot: {
          mode: mergedFilters.mode,
          filters: mergedFilters,
          listings: [],
        },
        a2uiPayloads: [{ type: 'QuickChips', chips: RELAX_QUICK_CHIPS }],
        assistantText:
          'Nu am găsit nicio proprietate care să respecte toate criteriile curente. Poți relaxa bugetul, extinde căutarea în toate cartierele sau reseta preferințele.',
      };
    }

    const targetCount = parsed.requestedCount ?? DEFAULT_RECOMMENDATION_COUNT;
    const topRecommendations = this.rankRecommendations(matched, parsed).slice(0, targetCount);
    const recommendationCard: CoreModels.RecommendedPropertiesCard = {
      type: 'RecommendedPropertiesCard',
      heading: this.buildRecommendationHeading(mergedFilters),
      items: topRecommendations.map(property => this.toRecommendedItem(property)),
    };
    const quickChips = this.buildContextualQuickChips(mergedFilters, matched);

    return {
      kind: 'success',
      stateSnapshot: {
        mode: mergedFilters.mode,
        filters: mergedFilters,
        listings: matched,
      },
      a2uiPayloads: [recommendationCard, { type: 'QuickChips', chips: quickChips }],
      assistantText: this.buildMatchSummaryText(
        mergedFilters,
        topRecommendations.length,
        parsed.requestedCount,
      ),
    };
  }

  private buildInspirationImagePlan(
    inspiration: InspirationReferencePayload,
    baseFilters: CoreModels.PropertyFilters,
    parsed: ParsedPreferences,
  ): MockAgentTurnPlan {
    const mergedFromText = mergeParsedPreferences(baseFilters, parsed);
    const normalizedHints = Array.from(
      new Set(
        [...inspiration.vibeHints, ...parsed.vibeTags]
          .map(hint => normalizeRomanianText(hint))
          .filter(hint => hint.length > 0),
      ),
    );
    const effectiveVibes =
      normalizedHints.length > 0 ? normalizedHints : ['modern', 'cozy', 'bright'];
    const wantsHouse = parsed.houseOnly || effectiveVibes.includes('house');
    const searchFilters: CoreModels.PropertyFilters = {
      ...mergedFromText,
      vibeTags: effectiveVibes,
    };

    let matched = this.findMatchingProperties(searchFilters, {
      ...parsed,
      houseOnly: wantsHouse,
    });
    let appliedFilters = searchFilters;

    if (matched.length === 0) {
      appliedFilters = {
        ...DEFAULT_FILTERS,
        mode: mergedFromText.mode,
        excludeIds: mergedFromText.excludeIds,
        vibeTags: effectiveVibes,
      };
      matched = this.findMatchingProperties(appliedFilters, {
        ...parsed,
        houseOnly: wantsHouse,
      });
    }

    if (matched.length === 0) {
      appliedFilters = {
        ...DEFAULT_FILTERS,
        excludeIds: mergedFromText.excludeIds,
        vibeTags: ['modern', 'cozy'],
      };
      matched = filterMockProperties(appliedFilters);
    }

    const ranked = [...matched].sort((left, right) => {
      const visualDiff =
        this.scoreVisualSimilarity(right, effectiveVibes) -
        this.scoreVisualSimilarity(left, effectiveVibes);

      if (visualDiff !== 0) {
        return visualDiff;
      }

      return right.vibeMatchPercent - left.vibeMatchPercent;
    });

    const targetCount = parsed.requestedCount ?? DEFAULT_RECOMMENDATION_COUNT;
    const topRecommendations = ranked.slice(0, targetCount);
    this._chatFilters = appliedFilters;
    this._lastChatListings = ranked;
    const styleSummary = effectiveVibes
      .slice(0, 3)
      .map(tag => VIBE_HINT_LABELS[tag] ?? tag)
      .join(', ');
    const recommendationCard: CoreModels.RecommendedPropertiesCard = {
      type: 'RecommendedPropertiesCard',
      heading: 'Locuințe similare cu poza de referință',
      items: topRecommendations.map(property => this.toRecommendedItem(property)),
    };
    const quickChips = this.buildContextualQuickChips(appliedFilters, ranked);

    return {
      kind: 'success',
      stateSnapshot: {
        mode: appliedFilters.mode,
        filters: appliedFilters,
        listings: ranked,
      },
      a2uiPayloads: [recommendationCard, { type: 'QuickChips', chips: quickChips }],
      assistantText: `Am analizat poza de referință „${inspiration.fileName}” (stil ${styleSummary}) și am găsit ${topRecommendations.length} locuințe cu atmosferă similară:`,
    };
  }

  private extractInspirationReference(input: RunAgentInput): InspirationReferencePayload | null {
    const props = this.extractForwardedProps(input);
    const rawImage = props['inspirationImage'];

    if (typeof rawImage !== 'string' || rawImage.trim().length === 0) {
      return null;
    }

    const rawHints = props['inspirationVibeHints'];
    const vibeHints = Array.isArray(rawHints)
      ? rawHints.filter(
          (item): item is string => typeof item === 'string' && item.trim().length > 0,
        )
      : [];
    const rawFileName = props['inspirationFileName'];
    const fileName =
      typeof rawFileName === 'string' && rawFileName.trim().length > 0
        ? rawFileName.trim()
        : 'poza-referinta.jpg';

    return {
      imageDataUrl: rawImage,
      vibeHints,
      fileName,
    };
  }

  private scoreVisualSimilarity(property: CoreModels.Property, hints: readonly string[]): number {
    let score = property.cozyScore + property.naturalLightScore;

    for (const hint of hints) {
      if (property.vibeTags.some(tag => tag.toLowerCase() === hint)) {
        score += 6;
      }
    }

    if (property.vibeTags.some(tag => tag.toLowerCase() === 'outdated-furniture')) {
      score -= 15;
    }

    return score;
  }

  private buildComparePlan(
    sharedState: Partial<CoreModels.CozyNestSharedState>,
    baseFilters: CoreModels.PropertyFilters,
  ): MockAgentTurnPlan {
    const candidateIds = this.resolveComparisonCandidateIds(sharedState, baseFilters);
    const comparison = buildMockPropertyComparison(candidateIds);

    if (comparison === null) {
      return {
        kind: 'success',
        a2uiPayloads: [{ type: 'QuickChips', chips: RELAX_QUICK_CHIPS }],
        assistantText:
          'Nu sunt suficiente proprietăți în lista curentă pentru comparație. Relaxează filtrele pentru a compara opțiunile.',
      };
    }

    const chips: readonly CoreModels.QuickChip[] = [
      {
        id: 'chip-compare-price',
        label: 'Analiză preț corect',
        prompt: 'Care este prețul corect?',
        icon: 'scale',
      },
      {
        id: 'chip-compare-reset',
        label: 'Resetează preferințele',
        prompt: 'Resetează preferințele',
        icon: 'rotate-ccw',
      },
    ];

    return {
      kind: 'success',
      a2uiPayloads: [
        { type: 'PropertyComparator', comparison },
        { type: 'QuickChips', chips },
      ],
      assistantText: comparison.summary,
    };
  }

  private buildFairPricePlan(
    sharedState: Partial<CoreModels.CozyNestSharedState>,
    baseFilters: CoreModels.PropertyFilters,
  ): MockAgentTurnPlan {
    const targetId = this.resolvePrimaryPropertyId(sharedState, baseFilters);
    const analysis = targetId === null ? null : buildMockPropertyAnalysis(targetId);

    if (analysis === null) {
      return {
        kind: 'success',
        a2uiPayloads: [{ type: 'QuickChips', chips: RELAX_QUICK_CHIPS }],
        assistantText: 'Nu am o proprietate activă de evaluat. Alege un anunț sau caută din nou.',
      };
    }

    const chips: readonly CoreModels.QuickChip[] = [
      {
        id: 'chip-price-compare',
        label: 'Compară opțiunile',
        prompt: 'Compară opțiunile disponibile',
        icon: 'columns',
      },
      {
        id: 'chip-price-reset',
        label: 'Resetează preferințele',
        prompt: 'Resetează preferințele',
        icon: 'rotate-ccw',
      },
    ];

    return {
      kind: 'success',
      a2uiPayloads: [
        { type: 'FairPriceCard', analysis: analysis.fairPrice },
        { type: 'QuickChips', chips },
      ],
      assistantText: analysis.fairPrice.negotiationArgument,
    };
  }

  private buildNextPreferenceQuestion(
    filters: CoreModels.PropertyFilters,
  ): CoreModels.PreferenceQuestionCard {
    if (filters.mode === 'all') {
      return {
        type: 'PreferenceQuestionCard',
        questionId: 'transaction-mode',
        question: 'Cauți de închiriat sau de cumpărat?',
        options: [
          {
            id: 'opt-rent',
            label: 'De închiriat',
            prompt: 'Caut un apartament de închiriat',
          },
          {
            id: 'opt-buy',
            label: 'De cumpărat',
            prompt: 'Caut un apartament de cumpărat',
          },
          {
            id: 'opt-all',
            label: 'Toate opțiunile',
            prompt: 'Arată-mi apartamente de închiriat și de cumpărat, 2 camere',
          },
        ],
      };
    }

    if (filters.neighborhoodId === null && (filters.searchQuery?.trim() ?? '').length === 0) {
      return this.buildNeighborhoodQuestionCard();
    }

    return this.buildRoomsAndBudgetQuestionCard(filters.mode);
  }

  private buildNeighborhoodQuestionCard(): CoreModels.PreferenceQuestionCard {
    return {
      type: 'PreferenceQuestionCard',
      questionId: 'neighborhood',
      question: 'În ce oraș sau cartier preferi?',
      options: [
        {
          id: 'opt-gheorgheni',
          label: 'Cluj-Napoca · Gheorgheni',
          prompt: 'Prefer în cartierul Gheorgheni',
        },
        { id: 'opt-bucuresti', label: 'București', prompt: 'Prefer în București' },
        { id: 'opt-brasov', label: 'Brașov', prompt: 'Prefer în Brașov' },
        { id: 'opt-timisoara', label: 'Timișoara', prompt: 'Prefer în Timișoara' },
        { id: 'opt-sibiu', label: 'Sibiu', prompt: 'Prefer în Sibiu' },
        { id: 'opt-iasi', label: 'Iași', prompt: 'Prefer în Iași' },
      ],
    };
  }

  private buildRoomsAndBudgetQuestionCard(
    mode: CoreModels.ListingFilterMode,
  ): CoreModels.PreferenceQuestionCard {
    if (mode === 'buy') {
      return {
        type: 'PreferenceQuestionCard',
        questionId: 'rooms-budget',
        question: 'Câte camere și ce buget ai în minte?',
        options: [
          {
            id: 'opt-buy-2',
            label: '2 camere sub 180.000 €',
            prompt: '2 camere de cumpărat sub 180000 euro',
          },
          {
            id: 'opt-buy-3',
            label: '3+ camere sub 270.000 €',
            prompt: '3 camere de cumpărat sub 270000 euro',
          },
        ],
      };
    }

    return {
      type: 'PreferenceQuestionCard',
      questionId: 'rooms-budget',
      question: 'Câte camere și ce buget ai în minte?',
      options: [
        {
          id: 'opt-rent-1',
          label: 'Garsonieră sub 450 €',
          prompt: 'Garsonieră de închiriat sub 450 euro',
        },
        {
          id: 'opt-rent-2',
          label: '2 camere sub 700 €',
          prompt: '2 camere de închiriat sub 700 euro',
        },
        {
          id: 'opt-rent-3',
          label: '3 camere sub 950 €',
          prompt: '3 camere de închiriat sub 950 euro',
        },
      ],
    };
  }

  private isModeOnlyFollowUp(
    parsed: ParsedPreferences,
    baseFilters: CoreModels.PropertyFilters,
  ): boolean {
    return (
      parsed.mode !== null &&
      parsed.neighborhoodId === null &&
      parsed.searchQuery === null &&
      parsed.rooms === null &&
      parsed.requestedCount === null &&
      parsed.maxPrice === null &&
      parsed.vibeTags.length === 0 &&
      parsed.featureKeywords.length === 0 &&
      baseFilters.neighborhoodId === null &&
      baseFilters.searchQuery === null &&
      baseFilters.rooms === null &&
      baseFilters.maxPrice === null
    );
  }

  private findMatchingProperties(
    filters: CoreModels.PropertyFilters,
    parsed: ParsedPreferences,
  ): readonly CoreModels.Property[] {
    const matched = filterMockProperties(filters);

    if (!parsed.houseOnly) {
      return matched;
    }

    return matched.filter(
      item =>
        item.vibeTags.some(tag => tag.toLowerCase() === 'house') ||
        normalizeRomanianText(item.title).includes('casa'),
    );
  }

  private rankRecommendations(
    matched: readonly CoreModels.Property[],
    parsed: ParsedPreferences,
  ): readonly CoreModels.Property[] {
    if (parsed.featureKeywords.length === 0) {
      return matched;
    }

    return [...matched].sort((left, right) => {
      const scoreDiff =
        this.scoreFeatureRelevance(right, parsed.featureKeywords) -
        this.scoreFeatureRelevance(left, parsed.featureKeywords);

      if (scoreDiff !== 0) {
        return scoreDiff;
      }

      if (left.price !== right.price) {
        return left.price - right.price;
      }

      return left.deltaPercent - right.deltaPercent;
    });
  }

  private scoreFeatureRelevance(
    property: CoreModels.Property,
    keywords: readonly string[],
  ): number {
    const normalizedText = normalizeRomanianText(`${property.title} ${property.description}`);
    let score = 0;

    for (const keyword of keywords) {
      if (keyword === 'modern') {
        if (normalizedText.includes('modern')) {
          score += 2;
        }
        if (
          property.vibeTags.some(tag => {
            const lower = tag.toLowerCase();

            return lower === 'modern' || lower === 'cozy';
          })
        ) {
          score += 1;
        }
      } else if (keyword === 'parc') {
        if (normalizedText.includes('parc')) {
          score += 2;
        }
      } else if (keyword === 'quiet') {
        if (
          property.vibeTags.some(tag => tag.toLowerCase() === 'quiet') ||
          normalizedText.includes('linist')
        ) {
          score += 2;
        }
      }
    }

    return score;
  }

  private toRecommendedItem(property: CoreModels.Property): CoreModels.RecommendedPropertyItem {
    return {
      id: property.id,
      title: property.title,
      neighborhoodName: property.neighborhoodName,
      sqm: property.sqm,
      floor: property.floor,
      highlight: this.buildPropertyHighlight(property),
      price: property.price,
      mode: property.mode,
      imageUrl: property.images[0] ?? DEFAULT_PROPERTY_IMAGE,
    };
  }

  private buildPropertyHighlight(property: CoreModels.Property): string {
    const parts: string[] = [];

    if (property.heatingType === 'central_own') {
      parts.push('Centrală proprie');
    }

    if (property.vibeTags.some(tag => tag.toLowerCase() === 'modern')) {
      parts.push('Mobilat modern');
    } else if (property.workFromHomeReady) {
      parts.push('Birou WFH');
    } else if (property.petFriendly) {
      parts.push('Pet-friendly');
    }

    if (parts.length === 0) {
      parts.push(`${property.sqm} mp • Etaj ${property.floor}`);
    }

    return parts.slice(0, 2).join(' • ');
  }

  private buildRecommendationHeading(filters: CoreModels.PropertyFilters): string {
    const neighborhood = filters.neighborhoodId
      ? findMockNeighborhoodById(filters.neighborhoodId)?.name
      : undefined;

    if (neighborhood) {
      return `Recomandări în ${neighborhood}`;
    }

    const queryLocation = filters.searchQuery?.trim();

    if (queryLocation && queryLocation.length > 0) {
      return `Recomandări în ${queryLocation}`;
    }

    return 'Recomandări potrivite';
  }

  private buildMatchSummaryText(
    filters: CoreModels.PropertyFilters,
    count: number,
    requestedCount: number | null,
  ): string {
    const noun = count === 1 ? 'locuință potrivită' : 'locuințe potrivite';
    const availabilityNote =
      requestedCount !== null && count < requestedCount
        ? ` (din cele ${requestedCount} cerute)`
        : '';
    const neighborhood = filters.neighborhoodId
      ? findMockNeighborhoodById(filters.neighborhoodId)?.name
      : undefined;

    if (neighborhood) {
      return `Am selectat ${count} ${noun} în ${neighborhood}${availabilityNote}:`;
    }

    const queryLocation = filters.searchQuery?.trim();

    if (queryLocation && queryLocation.length > 0) {
      return `Am selectat ${count} ${noun} în ${queryLocation}${availabilityNote}:`;
    }

    return `Am selectat ${count} ${noun} pentru preferințele tale${availabilityNote}:`;
  }

  private buildContextualQuickChips(
    filters: CoreModels.PropertyFilters,
    matched: readonly CoreModels.Property[],
  ): readonly CoreModels.QuickChip[] {
    const chips: CoreModels.QuickChip[] = [];

    if (filters.mode === 'buy') {
      chips.push({
        id: 'chip-budget-buy',
        label: 'Doar sub 180.000 €',
        prompt: 'Caută de cumpărat sub 180000 euro',
        icon: 'sliders',
      });
    } else {
      chips.push({
        id: 'chip-budget-rent',
        label: 'Doar sub 600 €',
        prompt: 'Doar sub 600 euro',
        icon: 'sliders',
      });
    }

    const altNeighborhood = filters.neighborhoodId === 'zorilor' ? 'Gheorgheni' : 'Zorilor';
    chips.push({
      id: 'chip-alt-neighborhood',
      label: `Vezi și în ${altNeighborhood}`,
      prompt: `Vezi opțiuni și în ${altNeighborhood}`,
      icon: 'map',
    });

    if (matched.length >= 2) {
      chips.push({
        id: 'chip-compare-options',
        label: 'Compară opțiunile',
        prompt: 'Compară opțiunile',
        icon: 'columns',
      });
    }

    chips.push({
      id: 'chip-fair-price',
      label: 'Analiză preț corect',
      prompt: 'Care este prețul corect?',
      icon: 'scale',
    });

    return chips;
  }

  private resolveComparisonCandidateIds(
    sharedState: Partial<CoreModels.CozyNestSharedState>,
    baseFilters: CoreModels.PropertyFilters,
  ): readonly string[] {
    const selected = sharedState.comparisonIds ?? [];

    if (selected.length >= 2) {
      return selected.slice(0, 3);
    }

    if (this._lastChatListings.length >= 2) {
      return this._lastChatListings.slice(0, 3).map(item => item.id);
    }

    const fromState = (sharedState.listings ?? []).slice(0, 3).map(item => item.id);

    if (fromState.length >= 2) {
      return fromState;
    }

    const fromFiltered = filterMockProperties(baseFilters)
      .slice(0, 3)
      .map(item => item.id);

    if (fromFiltered.length >= 2) {
      return fromFiltered;
    }

    return getMockRawProperties()
      .slice(0, 2)
      .map(item => item.id);
  }

  private resolvePrimaryPropertyId(
    sharedState: Partial<CoreModels.CozyNestSharedState>,
    baseFilters: CoreModels.PropertyFilters,
  ): string | null {
    if (sharedState.selectedPropertyId) {
      return sharedState.selectedPropertyId;
    }

    const firstFromChat = this._lastChatListings[0]?.id;

    if (firstFromChat) {
      return firstFromChat;
    }

    const firstFromState = sharedState.listings?.[0]?.id;

    if (firstFromState) {
      return firstFromState;
    }

    const firstFiltered = filterMockProperties(baseFilters)[0]?.id;

    if (firstFiltered) {
      return firstFiltered;
    }

    return getMockRawProperties()[0]?.id ?? null;
  }
}
