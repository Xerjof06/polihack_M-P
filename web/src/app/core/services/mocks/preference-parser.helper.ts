import type { CoreModels } from '@Core/models';
import {
  RENT_SCALE_PRICE_THRESHOLD,
  getMockNeighborhoods,
  normalizeRomanianText,
} from '@Core/services/mocks/mock-dataset.helper';

export const AGENT_ERROR_TRIGGER = '__agent_error__';

export type ParsedAgentIntent = 'error' | 'reset' | 'compare' | 'fair_price' | 'search';

export interface ParsedPreferences {
  readonly intent: ParsedAgentIntent;
  readonly mode: CoreModels.ListingFilterMode | null;
  readonly neighborhoodId: string | null;
  readonly searchQuery: string | null;
  readonly rooms: number | null;
  readonly requestedCount: number | null;
  readonly maxPrice: number | null;
  readonly vibeTags: readonly string[];
  readonly featureKeywords: readonly string[];
  readonly petFriendly: boolean | null;
  readonly centralHeatingOnly: boolean | null;
  readonly workFromHomeReady: boolean | null;
  readonly houseOnly: boolean;
  readonly relaxAllNeighborhoods: boolean;
  readonly relaxBudget: boolean;
  readonly hasExplicitCriteria: boolean;
}

const CITY_KEYWORDS: readonly { readonly pattern: RegExp; readonly query: string }[] = [
  { pattern: /\bcluj(?:\s*-\s*napoca|\s+napoca)?\b/, query: 'Cluj-Napoca' },
  { pattern: /\bbucuresti\b/, query: 'București' },
  { pattern: /\bbrasov\b/, query: 'Brașov' },
  { pattern: /\btimisoara\b/, query: 'Timișoara' },
  { pattern: /\bsibiu\b/, query: 'Sibiu' },
  { pattern: /\biasi\b/, query: 'Iași' },
];

const STREET_KEYWORDS: readonly { readonly pattern: RegExp; readonly query: string }[] = [
  { pattern: /\bnapoca\b/, query: 'napoca' },
  { pattern: /\balbini\b/, query: 'albini' },
  { pattern: /\bunirii\b/, query: 'unirii' },
  { pattern: /\bfloresti\b/, query: 'floresti' },
  { pattern: /\bobservator(?:ului)?\b/, query: 'observator' },
  { pattern: /\bvaida\b/, query: 'vaida' },
  { pattern: /\bdetunata\b/, query: 'detunata' },
  { pattern: /\bfaget(?:ului)?\b/, query: 'faget' },
  { pattern: /\bdonath\b/, query: 'donath' },
  { pattern: /\bcarol\b/, query: 'carol' },
  { pattern: /\bmitropoliei\b/, query: 'mitropoliei' },
];

function parseBudgetNumber(raw: string): number | null {
  const digits = raw.replace(/[.,\s]/g, '');

  if (digits.length === 0) {
    return null;
  }

  const parsed = Number(digits);

  return Number.isFinite(parsed) && parsed > 0 ? parsed : null;
}

function extractMaxBudget(normalized: string): number | null {
  const boundedMatch =
    /(?:sub|maxim|max|pana la|buget(?:\s+de)?|<=?)\s*(\d[\d.,]*)\s*(?:€|eur|euro)?/.exec(
      normalized,
    );

  if (boundedMatch?.[1]) {
    return parseBudgetNumber(boundedMatch[1]);
  }

  const currencyMatch = /\b(\d[\d.,]*)\s*(?:€|eur|euro)\b/.exec(normalized);

  if (currencyMatch?.[1]) {
    return parseBudgetNumber(currencyMatch[1]);
  }

  return null;
}

const WORD_COUNTS: Readonly<Record<string, number>> = {
  doua: 2,
  doi: 2,
  trei: 3,
  patru: 4,
  cinci: 5,
  sase: 6,
  sapte: 7,
  opt: 8,
  noua: 9,
  zece: 10,
};

const LISTING_NOUN_PATTERN =
  '(?:apartament\\w*|locuint\\w*|proprietat\\w*|cas[aeă]\\w*|garsonier\\w*|studi\\w*|optiun\\w*|ofert\\w*|recomandar\\w*|rezultat\\w*)';

function clampRequestedCount(value: number): number | null {
  if (!Number.isFinite(value) || value < 1) {
    return null;
  }

  return Math.min(20, Math.trunc(value));
}

function extractRequestedCount(normalized: string): number | null {
  if (/\b(?:un singur|o singura)\b/.test(normalized)) {
    return 1;
  }

  const numericBeforeNoun = new RegExp(`\\b(\\d{1,2})\\s+${LISTING_NOUN_PATTERN}\\b`).exec(
    normalized,
  );

  if (numericBeforeNoun?.[1]) {
    return clampRequestedCount(Number(numericBeforeNoun[1]));
  }

  const topMatch = /\b(?:top|primele|primii)\s+(\d{1,2})\b/.exec(normalized);

  if (topMatch?.[1]) {
    return clampRequestedCount(Number(topMatch[1]));
  }

  const verbCountMatch =
    /\b(?:arata(?:-mi)?|da(?:-mi)?|afiseaza(?:-mi)?|recomanda(?:-mi)?|gaseste(?:-mi)?)\s+(\d{1,2})\b(?!\s*(?:camer|€|eur|euro|mp\b|m2\b))/.exec(
      normalized,
    );

  if (verbCountMatch?.[1]) {
    return clampRequestedCount(Number(verbCountMatch[1]));
  }

  const wordBeforeNoun = new RegExp(
    `\\b(doua|doi|trei|patru|cinci|sase|sapte|opt|noua|zece)\\s+${LISTING_NOUN_PATTERN}\\b`,
  ).exec(normalized);

  if (wordBeforeNoun?.[1]) {
    const mapped = WORD_COUNTS[wordBeforeNoun[1]];

    if (mapped !== undefined) {
      return mapped;
    }
  }

  return null;
}

function extractRooms(normalized: string): number | null {
  const largeMatch = /\b([4-9]|\d{2,})\s*camer/.exec(normalized);

  if (largeMatch?.[1]) {
    const parsed = Number(largeMatch[1]);

    return Number.isFinite(parsed) ? parsed : null;
  }

  if (/\bgarsonier/.test(normalized) || /\b(?:1|o)\s*camer/.test(normalized)) {
    return 1;
  }

  if (/\b(?:2|doua)\s*camer/.test(normalized)) {
    return 2;
  }

  if (/\b(?:3|trei)\s*camer/.test(normalized)) {
    return 3;
  }

  return null;
}

function extractMode(normalized: string): CoreModels.ListingFilterMode | null {
  if (/\b(ambele|toate modurile|chirie sau cumparare)\b/.test(normalized)) {
    return 'all';
  }

  if (/\b(inchiriat|chirie|inchiriere|inchiriez)\b/.test(normalized)) {
    return 'rent';
  }

  if (/\b(cumpar|cumparat|cumparare|vanzare|achizitie)\b/.test(normalized)) {
    return 'buy';
  }

  return null;
}

function extractCityQuery(normalized: string): string | null {
  for (const entry of CITY_KEYWORDS) {
    if (entry.pattern.test(normalized)) {
      return entry.query;
    }
  }

  return null;
}

function extractNeighborhoodId(normalized: string, cityQuery: string | null): string | null {
  const normalizedCity = cityQuery !== null ? normalizeRomanianText(cityQuery) : null;
  const candidates = [...getMockNeighborhoods()].sort((left, right) => {
    const leftCityMatch =
      normalizedCity !== null && normalizeRomanianText(left.city) === normalizedCity ? 1 : 0;
    const rightCityMatch =
      normalizedCity !== null && normalizeRomanianText(right.city) === normalizedCity ? 1 : 0;

    if (rightCityMatch !== leftCityMatch) {
      return rightCityMatch - leftCityMatch;
    }

    return right.name.length - left.name.length;
  });

  for (const neighborhood of candidates) {
    const normalizedName = normalizeRomanianText(neighborhood.name);
    const normalizedId = normalizeRomanianText(neighborhood.id);

    if (
      normalized.includes(normalizedName) ||
      normalized.includes(normalizedId) ||
      normalized.includes(normalizedId.replaceAll('-', ' '))
    ) {
      return neighborhood.id;
    }
  }

  if (/\bcentral\b/.test(normalized)) {
    return normalizedCity === 'sibiu' ? 'sibiu-centru' : 'centru';
  }

  return null;
}

function extractStreetQuery(normalized: string): string | null {
  for (const entry of STREET_KEYWORDS) {
    if (entry.pattern.test(normalized)) {
      if (entry.query === 'napoca' && /\bcluj[\s-]+napoca\b/.test(normalized)) {
        continue;
      }

      return entry.query;
    }
  }

  return null;
}

function resolveIntent(normalized: string, maxPrice: number | null): ParsedAgentIntent {
  if (normalized === AGENT_ERROR_TRIGGER) {
    return 'error';
  }

  if (
    /\b(?:reseteaza|resetare|sterge filtr|toate preferintele)/.test(normalized) ||
    normalized === 'reset'
  ) {
    return 'reset';
  }

  if (/\b(?:compara|comparati|fata in fata)/.test(normalized)) {
    return 'compare';
  }

  if (
    /\b(?:pret corect|analiza pret|fair price|negoci|cost real|utilitati)/.test(normalized) ||
    (/\bpret(?:ul)?\b/.test(normalized) && maxPrice === null)
  ) {
    return 'fair_price';
  }

  return 'search';
}

export function parseRomanianPreferences(message: string): ParsedPreferences {
  const normalized = normalizeRomanianText(message);
  const maxPrice = extractMaxBudget(normalized);
  const intent = resolveIntent(normalized, maxPrice);

  if (intent === 'error') {
    return {
      intent,
      mode: null,
      neighborhoodId: null,
      searchQuery: null,
      rooms: null,
      requestedCount: null,
      maxPrice: null,
      vibeTags: [],
      featureKeywords: [],
      petFriendly: null,
      centralHeatingOnly: null,
      workFromHomeReady: null,
      houseOnly: false,
      relaxAllNeighborhoods: false,
      relaxBudget: false,
      hasExplicitCriteria: false,
    };
  }

  const mode = extractMode(normalized);
  const relaxAllNeighborhoods = /\b(?:toate cartierele|toate orasele)\b/.test(normalized);
  const relaxBudget = /\bmareste bugetul\b/.test(normalized);
  const cityQuery = relaxAllNeighborhoods ? null : extractCityQuery(normalized);
  const neighborhoodId = relaxAllNeighborhoods
    ? null
    : extractNeighborhoodId(normalized, cityQuery);
  const streetQuery = relaxAllNeighborhoods ? null : extractStreetQuery(normalized);
  const searchQuery =
    streetQuery ?? (neighborhoodId === null && cityQuery !== null ? cityQuery : null);
  const rooms = extractRooms(normalized);
  const requestedCount = extractRequestedCount(normalized);

  const vibeTags: string[] = [];
  const featureKeywords: string[] = [];
  let petFriendly: boolean | null = null;
  let centralHeatingOnly: boolean | null = null;
  let workFromHomeReady: boolean | null = null;
  let houseOnly = false;

  if (/\b(mobilat modern|modern|scandinav|cozy)\b/.test(normalized)) {
    vibeTags.push('modern', 'cozy');
    featureKeywords.push('modern');
  }

  if (/\b(aproape de parc|parc)\b/.test(normalized)) {
    featureKeywords.push('parc');
  }

  if (/\bcentrala\b/.test(normalized)) {
    centralHeatingOnly = true;
    featureKeywords.push('centrala');
  }

  if (/\b(pet[-\s]?friendly|animale)\b/.test(normalized)) {
    petFriendly = true;
    featureKeywords.push('pet-friendly');
  }

  if (/\b(birou|wfh|work from home)\b/.test(normalized)) {
    workFromHomeReady = true;
    featureKeywords.push('wfh');
  }

  if (/\b(linistit|liniste)\b/.test(normalized)) {
    featureKeywords.push('quiet');
  }

  if (/\b(?:casa|case)\b/.test(normalized)) {
    houseOnly = true;
    featureKeywords.push('casa');
  }

  const hasExplicitCriteria =
    mode !== null ||
    neighborhoodId !== null ||
    searchQuery !== null ||
    rooms !== null ||
    requestedCount !== null ||
    maxPrice !== null ||
    vibeTags.length > 0 ||
    featureKeywords.length > 0 ||
    petFriendly === true ||
    centralHeatingOnly === true ||
    workFromHomeReady === true ||
    houseOnly ||
    relaxAllNeighborhoods ||
    relaxBudget;

  return {
    intent,
    mode,
    neighborhoodId,
    searchQuery,
    rooms,
    requestedCount,
    maxPrice,
    vibeTags,
    featureKeywords,
    petFriendly,
    centralHeatingOnly,
    workFromHomeReady,
    houseOnly,
    relaxAllNeighborhoods,
    relaxBudget,
    hasExplicitCriteria,
  };
}

export function mergeParsedPreferences(
  base: CoreModels.PropertyFilters,
  parsed: ParsedPreferences,
): CoreModels.PropertyFilters {
  if (parsed.intent === 'reset') {
    return {
      mode: 'all',
      maxPrice: null,
      minSqm: null,
      rooms: null,
      neighborhoodId: null,
      vibeTags: [],
      petFriendly: false,
      centralHeatingOnly: false,
      workFromHomeReady: false,
      excludeIds: base.excludeIds,
      searchQuery: null,
    };
  }

  let nextMode: CoreModels.ListingFilterMode = parsed.mode ?? base.mode;
  let nextMaxPrice: number | null = base.maxPrice;

  if (parsed.mode !== null && parsed.mode !== base.mode) {
    if (parsed.mode === 'all') {
      nextMaxPrice = null;
    } else if (
      parsed.mode === 'rent' &&
      nextMaxPrice !== null &&
      nextMaxPrice > RENT_SCALE_PRICE_THRESHOLD
    ) {
      nextMaxPrice = null;
    } else if (
      parsed.mode === 'buy' &&
      nextMaxPrice !== null &&
      nextMaxPrice <= RENT_SCALE_PRICE_THRESHOLD
    ) {
      nextMaxPrice = null;
    }
  }

  if (parsed.maxPrice !== null) {
    nextMaxPrice = parsed.maxPrice;

    if (parsed.mode === null && nextMode === 'all') {
      nextMode = parsed.maxPrice <= RENT_SCALE_PRICE_THRESHOLD ? 'rent' : 'buy';
    }
  } else if (parsed.relaxBudget) {
    nextMaxPrice =
      base.maxPrice !== null ? Math.round(base.maxPrice * 1.3) : nextMode === 'buy' ? 300000 : null;
  }

  return {
    ...base,
    mode: nextMode,
    maxPrice: nextMaxPrice,
    rooms: parsed.rooms ?? base.rooms,
    neighborhoodId: parsed.relaxAllNeighborhoods
      ? null
      : parsed.neighborhoodId !== null
        ? parsed.neighborhoodId
        : parsed.searchQuery !== null
          ? null
          : base.neighborhoodId,
    searchQuery: parsed.relaxAllNeighborhoods
      ? null
      : parsed.searchQuery !== null
        ? parsed.searchQuery
        : parsed.neighborhoodId !== null
          ? null
          : base.searchQuery,
    vibeTags: parsed.vibeTags.length > 0 ? parsed.vibeTags : base.vibeTags,
    petFriendly: parsed.petFriendly ?? base.petFriendly,
    centralHeatingOnly: parsed.centralHeatingOnly ?? base.centralHeatingOnly,
    workFromHomeReady: parsed.workFromHomeReady ?? base.workFromHomeReady,
  };
}
