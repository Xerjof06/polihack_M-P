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

export class CnMockAgUiAgent extends CnBaseMockAgUiAgent {
  public constructor(config: MockAgUiAgentConfig = {}) {
    super({
      description: 'CozyNest Cluj-Napoca mock real-estate assistant',
      ...config,
    });
  }

  protected override resolveStepName(input: RunAgentInput): string {
    const parsed = parseRomanianPreferences(this.extractLatestUserText(input));

    switch (parsed.intent) {
      case 'compare':
        return 'Compar proprietățile selectate...';
      case 'fair_price':
        return 'Calculez prețul corect...';
      case 'viewing':
        return 'Pregătesc programarea vizionării...';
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
    const baseFilters = sharedState.filters ?? DEFAULT_FILTERS;
    const parsed = parseRomanianPreferences(latestText);

    if (parsed.intent === 'error') {
      return {
        kind: 'error',
        code: 'mock-agent-error',
        message: 'Simulare eroare de conexiune cu asistentul CozyNest. Încearcă din nou.',
      };
    }

    if (parsed.intent === 'compare') {
      return this.buildComparePlan(sharedState, baseFilters);
    }

    if (parsed.intent === 'fair_price') {
      return this.buildFairPricePlan(sharedState, baseFilters);
    }

    if (parsed.intent === 'viewing') {
      return this.buildViewingPlan(sharedState, baseFilters);
    }

    const mergedFilters = mergeParsedPreferences(baseFilters, parsed);

    if (parsed.intent === 'search' && !parsed.hasExplicitCriteria) {
      const questionCard = this.buildNextPreferenceQuestion(mergedFilters);

      return {
        kind: 'success',
        a2uiPayloads: [questionCard],
        assistantText:
          'Te ajut să restrângem rapid căutarea în Cluj-Napoca. Alege opțiunea care ți se potrivește:',
      };
    }

    if (
      parsed.intent === 'search' &&
      this.isModeOnlyFollowUp(parsed, baseFilters) &&
      parsed.mode !== 'all'
    ) {
      const listingsForMode = filterMockProperties(mergedFilters);
      const neighborhoodQuestion = this.buildNeighborhoodQuestionCard();

      return {
        kind: 'success',
        stateSnapshot: {
          mode: mergedFilters.mode,
          filters: mergedFilters,
          listings: listingsForMode,
        },
        a2uiPayloads: [neighborhoodQuestion],
        assistantText: `Am setat căutarea pentru ${mergedFilters.mode === 'rent' ? 'închiriere' : 'cumpărare'}. În ce cartier preferi să căutăm?`,
      };
    }

    const matched = this.findMatchingProperties(mergedFilters, parsed);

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

    const topRecommendations = this.rankRecommendations(matched, parsed).slice(0, 3);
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
      assistantText: this.buildMatchSummaryText(mergedFilters, topRecommendations.length),
    };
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
          'Selectează cel puțin 2 proprietăți din listă sau relaxează filtrele pentru a le compara.',
      };
    }

    const chips: readonly CoreModels.QuickChip[] = [
      {
        id: 'chip-compare-viewing',
        label: 'Programează vizionare',
        prompt: 'Programează vizionare pentru prima opțiune',
        icon: 'calendar',
      },
      {
        id: 'chip-compare-price',
        label: 'Analiză preț corect',
        prompt: 'Care este prețul corect?',
        icon: 'scale',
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
        id: 'chip-price-viewing',
        label: 'Programează vizionare',
        prompt: 'Programează vizionare',
        icon: 'calendar',
      },
      {
        id: 'chip-price-compare',
        label: 'Compară opțiunile',
        prompt: 'Compară opțiunile disponibile',
        icon: 'columns',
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

  private buildViewingPlan(
    sharedState: Partial<CoreModels.CozyNestSharedState>,
    baseFilters: CoreModels.PropertyFilters,
  ): MockAgentTurnPlan {
    const targetId = this.resolvePrimaryPropertyId(sharedState, baseFilters);
    const analysis = targetId === null ? null : buildMockPropertyAnalysis(targetId);

    if (analysis === null) {
      return {
        kind: 'success',
        a2uiPayloads: [{ type: 'QuickChips', chips: RELAX_QUICK_CHIPS }],
        assistantText:
          'Nu am găsit o proprietate selectată pentru vizionare. Alege mai întâi un apartament.',
      };
    }

    const tomorrow = new Date(Date.now() + 86_400_000);
    tomorrow.setHours(17, 0, 0, 0);
    const suggestedPrice =
      analysis.fairPrice.deltaPercent > 4 ? analysis.fairPrice.suggestedNegotiationTarget : null;
    const unit = analysis.property.mode === 'rent' ? 'EUR/lună' : 'EUR';

    const messageToOwner =
      suggestedPrice !== null
        ? `Bună ziua! Sunt interesat(ă) de „${analysis.property.title}” în ${analysis.neighborhood.name}. Doresc să programăm o vizionare și propun o ofertă de ${suggestedPrice} ${unit} pe termen lung.`
        : `Bună ziua! Sunt interesat(ă) de apartamentul „${analysis.property.title}” din ${analysis.neighborhood.name} și aș dori să stabilim o vizionare.`;

    const draft: CoreModels.ViewingBookingDraft = {
      propertyId: analysis.property.id,
      propertyTitle: analysis.property.title,
      listingPrice: analysis.property.price,
      suggestedPrice,
      proposedDateTime: tomorrow.toISOString(),
      messageToOwner,
    };

    return {
      kind: 'success',
      a2uiPayloads: [{ type: 'ViewingConfirmationForm', draft }],
      assistantText: `Am pregătit cererea de vizionare pentru „${analysis.property.title}”. Verifică detaliile și confirmă trimiterea.`,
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
      question: 'În ce cartier din Cluj-Napoca preferi?',
      options: [
        { id: 'opt-gheorgheni', label: 'Gheorgheni', prompt: 'Prefer în cartierul Gheorgheni' },
        { id: 'opt-zorilor', label: 'Zorilor', prompt: 'Prefer în cartierul Zorilor' },
        { id: 'opt-manastur', label: 'Mănăștur', prompt: 'Prefer în cartierul Mănăștur' },
        { id: 'opt-centru', label: 'Centru', prompt: 'Prefer în Centru' },
        { id: 'opt-grigorescu', label: 'Grigorescu', prompt: 'Prefer în cartierul Grigorescu' },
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

    return 'Recomandări potrivite';
  }

  private buildMatchSummaryText(filters: CoreModels.PropertyFilters, count: number): string {
    const noun = count === 1 ? 'apartament potrivit' : 'apartamente potrivite';
    const neighborhood = filters.neighborhoodId
      ? findMockNeighborhoodById(filters.neighborhoodId)?.name
      : undefined;

    if (neighborhood) {
      return `Am selectat ${count} ${noun} în ${neighborhood}:`;
    }

    return `Am selectat ${count} ${noun} pentru preferințele tale:`;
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
      id: 'chip-schedule-viewing',
      label: 'Programează vizionare',
      prompt: 'Programează vizionare',
      icon: 'calendar',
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
