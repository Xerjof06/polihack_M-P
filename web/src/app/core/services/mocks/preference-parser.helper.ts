import type { CoreModels } from '@Core/models';
import {
  RENT_SCALE_PRICE_THRESHOLD,
  getMockNeighborhoods,
  normalizeRomanianText,
} from '@Core/services/mocks/mock-dataset.helper';

export const AGENT_ERROR_TRIGGER = '__agent_error__';

export type ParsedAgentIntent = 'error' | 'reset' | 'compare' | 'fair_price' | 'viewing' | 'search';

export interface ParsedPreferences {
  readonly intent: ParsedAgentIntent;
  readonly mode: CoreModels.ListingFilterMode | null;
  readonly neighborhoodId: string | null;
  readonly searchQuery: string | null;
  readonly rooms: number | null;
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

function extractNeighborhoodId(normalized: string): string | null {
  for (const neighborhood of getMockNeighborhoods()) {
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
    return 'centru';
  }

  return null;
}

function extractStreetQuery(normalized: string): string | null {
  for (const entry of STREET_KEYWORDS) {
    if (entry.pattern.test(normalized)) {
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

  if (/\b(?:vizionar|programeaz|rezerv)/.test(normalized)) {
    return 'viewing';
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
  const relaxAllNeighborhoods = /\btoate cartierele\b/.test(normalized);
  const relaxBudget = /\bmareste bugetul\b/.test(normalized);
  const neighborhoodId = relaxAllNeighborhoods ? null : extractNeighborhoodId(normalized);
  const searchQuery = relaxAllNeighborhoods ? null : extractStreetQuery(normalized);
  const rooms = extractRooms(normalized);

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

  if (/\bcasa\b/.test(normalized)) {
    houseOnly = true;
    featureKeywords.push('casa');
  }

  const hasExplicitCriteria =
    mode !== null ||
    neighborhoodId !== null ||
    searchQuery !== null ||
    rooms !== null ||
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
      : (parsed.neighborhoodId ?? base.neighborhoodId),
    searchQuery: parsed.relaxAllNeighborhoods ? null : (parsed.searchQuery ?? base.searchQuery),
    vibeTags: parsed.vibeTags.length > 0 ? parsed.vibeTags : base.vibeTags,
    petFriendly: parsed.petFriendly ?? base.petFriendly,
    centralHeatingOnly: parsed.centralHeatingOnly ?? base.centralHeatingOnly,
    workFromHomeReady: parsed.workFromHomeReady ?? base.workFromHomeReady,
  };
}
