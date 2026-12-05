import type { CoreModels } from '@Core/models';
import rawNeighborhoodsJson from '@Datasets/cluj-neighborhoods.json';
import rawPropertiesJson from '@Datasets/cluj-properties.json';

export const ERROR_TRIGGER_QUERY = '__error__';
export const RENT_SCALE_PRICE_THRESHOLD = 5000;
export const DEFAULT_PROPERTY_IMAGE = '/images/properties/placeholder.jpg';

export interface MockRawProperty {
  readonly id: string;
  readonly title: string;
  readonly mode: CoreModels.ListingMode;
  readonly price: number;
  readonly sqm: number;
  readonly rooms: number;
  readonly floor: number;
  readonly totalFloors: number;
  readonly hasElevator: boolean;
  readonly buildYear: number;
  readonly neighborhoodId: string;
  readonly address: string;
  readonly lat: number;
  readonly lng: number;
  readonly heatingType: CoreModels.HeatingType;
  readonly insulated: boolean;
  readonly petFriendly: boolean;
  readonly workFromHomeReady: boolean;
  readonly naturalLightScore: number;
  readonly cozyScore: number;
  readonly vibeTags: readonly string[];
  readonly images: readonly string[];
  readonly description: string;
  readonly redFlags: readonly string[];
  readonly ownerContact: string;
}

function isListingMode(value: string): value is CoreModels.ListingMode {
  return value === 'rent' || value === 'buy';
}

function isHeatingType(value: string): value is CoreModels.HeatingType {
  return value === 'central_own' || value === 'district' || value === 'electric';
}

const NEIGHBORHOODS: readonly CoreModels.Neighborhood[] = rawNeighborhoodsJson.map(item => ({
  id: item.id,
  name: item.name,
  city: item.city,
  avgRentPerSqm: item.avgRentPerSqm,
  avgBuyPerSqm: item.avgBuyPerSqm,
  developmentPotentialScore: item.developmentPotentialScore,
  quietnessScore: item.quietnessScore,
  transitScore: item.transitScore,
  upcomingProjects: [...item.upcomingProjects],
}));

const NEIGHBORHOOD_BY_ID: ReadonlyMap<string, CoreModels.Neighborhood> = new Map(
  NEIGHBORHOODS.map(neighborhood => [neighborhood.id.toLowerCase(), neighborhood]),
);

const RAW_PROPERTIES: readonly MockRawProperty[] = rawPropertiesJson.flatMap(item => {
  if (!isListingMode(item.mode) || !isHeatingType(item.heatingType)) {
    return [];
  }

  return [
    {
      id: item.id,
      title: item.title,
      mode: item.mode,
      price: item.price,
      sqm: item.sqm,
      rooms: item.rooms,
      floor: item.floor,
      totalFloors: item.totalFloors,
      hasElevator: item.hasElevator,
      buildYear: item.buildYear,
      neighborhoodId: item.neighborhoodId,
      address: item.address,
      lat: item.lat,
      lng: item.lng,
      heatingType: item.heatingType,
      insulated: item.insulated,
      petFriendly: item.petFriendly,
      workFromHomeReady: item.workFromHomeReady,
      naturalLightScore: item.naturalLightScore,
      cozyScore: item.cozyScore,
      vibeTags: [...item.vibeTags],
      images: [...item.images],
      description: item.description,
      redFlags: [...item.redFlags],
      ownerContact: item.ownerContact,
    },
  ];
});

const RAW_PROPERTY_BY_ID: ReadonlyMap<string, MockRawProperty> = new Map(
  RAW_PROPERTIES.map(property => [property.id.toLowerCase(), property]),
);

export function normalizeRomanianText(value: string): string {
  return value
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .trim();
}

export function getMockNeighborhoods(): readonly CoreModels.Neighborhood[] {
  return NEIGHBORHOODS;
}

export function findMockNeighborhoodById(id: string): CoreModels.Neighborhood | undefined {
  return NEIGHBORHOOD_BY_ID.get(id.trim().toLowerCase());
}

export function getMockRawProperties(): readonly MockRawProperty[] {
  return RAW_PROPERTIES;
}

export function findMockRawPropertyById(id: string): MockRawProperty | undefined {
  return RAW_PROPERTY_BY_ID.get(id.trim().toLowerCase());
}

function roundTo(value: number, decimals: number): number {
  const factor = 10 ** decimals;

  return Math.round(value * factor) / factor;
}

function clamp(value: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, value));
}

function formatSignedDelta(deltaPercent: number): string {
  if (deltaPercent === 0) {
    return '0';
  }

  const sign = deltaPercent > 0 ? '+' : '';

  return `${sign}${deltaPercent.toFixed(1)}`;
}

function applyBuildYearAdjustment(buildYear: number, factors: string[]): number {
  if (buildYear >= 2020) {
    factors.push('Construcție nouă (2020+): +8%');

    return 0.08;
  }

  if (buildYear >= 2010) {
    factors.push('Imobil modern (2010–2019): +4%');

    return 0.04;
  }

  if (buildYear < 1985) {
    factors.push('Imobil vechi (înainte de 1985): -6%');

    return -0.06;
  }

  return 0;
}

function applyHeatingAdjustment(heatingType: CoreModels.HeatingType, factors: string[]): number {
  if (heatingType === 'central_own') {
    factors.push('Centrală termică proprie: +5%');

    return 0.05;
  }

  if (heatingType === 'electric') {
    factors.push('Încălzire electrică costisitoare iarna: -7%');

    return -0.07;
  }

  factors.push('Încălzire centralizată (termoficare): 0%');

  return 0;
}

function applyFloorAndElevatorAdjustment(
  floor: number,
  hasElevator: boolean,
  factors: string[],
): number {
  if (floor >= 4 && !hasElevator) {
    factors.push(`Etaj ${floor} fără lift: -9%`);

    return -0.09;
  }

  if (floor === 0) {
    factors.push('Poziționare la parter: -4%');

    return -0.04;
  }

  if (hasElevator && floor >= 2) {
    factors.push('Bloc dotat cu lift: +2%');

    return 0.02;
  }

  return 0;
}

function applyInsulationAdjustment(insulated: boolean, factors: string[]): number {
  if (insulated) {
    factors.push('Bloc termoizolat: +3%');

    return 0.03;
  }

  factors.push('Lipsă termoizolație exterioară: -5%');

  return -0.05;
}

function applyVibeAndConditionAdjustment(property: MockRawProperty, factors: string[]): number {
  let adjustment = 0;

  if (property.vibeTags.some(tag => tag.toLowerCase() === 'outdated-furniture')) {
    adjustment -= 0.1;
    factors.push('Mobilier învechit (necesită reîmprospătare): -10%');
  } else if (
    property.vibeTags.some(tag => {
      const normalized = tag.toLowerCase();

      return normalized === 'scandinavian' || normalized === 'modern';
    })
  ) {
    adjustment += 0.05;
    factors.push('Finisaje scandinave / moderne: +5%');
  }

  if (property.cozyScore >= 8) {
    adjustment += 0.04;
    factors.push(`Scor cozy ridicat (${property.cozyScore}/10): +4%`);
  }

  return adjustment;
}

function resolveVerdict(
  property: MockRawProperty,
  deltaPercent: number,
): CoreModels.FairPriceVerdict {
  if (
    property.redFlags.length >= 2 ||
    (property.floor >= 4 && !property.hasElevator && property.heatingType === 'electric')
  ) {
    return 'suspicious_red_flags';
  }

  if (deltaPercent <= -5) {
    return 'great_deal';
  }

  if (deltaPercent <= 5) {
    return 'fair';
  }

  if (deltaPercent <= 15) {
    return 'slightly_overpriced';
  }

  return 'overpriced';
}

function resolveNegotiationTarget(
  property: MockRawProperty,
  expectedFairPrice: number,
  verdict: CoreModels.FairPriceVerdict,
): number {
  if (verdict === 'great_deal') {
    return property.price;
  }

  if (verdict === 'suspicious_red_flags') {
    const discounted = Math.min(property.price, expectedFairPrice) * 0.9;

    return property.mode === 'rent' ? Math.round(discounted) : Math.round(discounted / 500) * 500;
  }

  if (verdict === 'fair') {
    const slightlyLower = property.price * 0.96;

    return property.mode === 'rent'
      ? Math.round(slightlyLower)
      : Math.round(slightlyLower / 500) * 500;
  }

  return expectedFairPrice;
}

function buildNegotiationArgument(
  property: MockRawProperty,
  neighborhood: CoreModels.Neighborhood,
  expectedFairPrice: number,
  deltaPercent: number,
  verdict: CoreModels.FairPriceVerdict,
  target: number,
): string {
  const unit = property.mode === 'rent' ? 'EUR/lună' : 'EUR';
  const signedDelta = formatSignedDelta(deltaPercent);

  if (verdict === 'suspicious_red_flags') {
    return `Atenție: proprietatea are semnale de risc (${property.redFlags.join('; ')}). Dacă decizi să mergi mai departe, propune maxim ${Math.round(target)} ${unit} pentru a compensa costurile ascunse.`;
  }

  if (verdict === 'slightly_overpriced' || verdict === 'overpriced') {
    return `Prețul listat este cu ${signedDelta}% peste valoarea corectă estimată în ${neighborhood.name} (${Math.round(expectedFairPrice)} ${unit}). Ai argument solid să negociezi spre ${Math.round(target)} ${unit}.`;
  }

  if (verdict === 'great_deal') {
    return `Preț excelent (${signedDelta}% sub valoarea estimată de ${Math.round(expectedFairPrice)} ${unit}). Merită să rezervi vizionarea rapid la ${Math.round(property.price)} ${unit}.`;
  }

  return `Preț aliniat cu piața din ${neighborhood.name} (estimare corectă ${Math.round(expectedFairPrice)} ${unit}). Poți încerca o negociere politicoasă la ${Math.round(target)} ${unit} pentru contract pe termen lung.`;
}

export function computeFairPrice(
  property: MockRawProperty,
  neighborhood: CoreModels.Neighborhood,
): CoreModels.FairPriceAnalysis {
  const baselinePerSqm =
    property.mode === 'rent' ? neighborhood.avgRentPerSqm : neighborhood.avgBuyPerSqm;
  const pricePerSqm = roundTo(property.price / property.sqm, 2);
  const factors: string[] = [`Media cartierului ${neighborhood.name}: ${baselinePerSqm} EUR/mp`];

  let adjustmentSum = 0;
  adjustmentSum += applyBuildYearAdjustment(property.buildYear, factors);
  adjustmentSum += applyHeatingAdjustment(property.heatingType, factors);
  adjustmentSum += applyFloorAndElevatorAdjustment(property.floor, property.hasElevator, factors);
  adjustmentSum += applyInsulationAdjustment(property.insulated, factors);
  adjustmentSum += applyVibeAndConditionAdjustment(property, factors);

  const multiplier = Math.max(0.65, 1 + adjustmentSum);
  const rawExpected = baselinePerSqm * property.sqm * multiplier;
  const expectedFairPrice =
    property.mode === 'rent' ? Math.round(rawExpected) : Math.round(rawExpected / 500) * 500;
  const deltaPercent =
    expectedFairPrice > 0
      ? roundTo(((property.price - expectedFairPrice) / expectedFairPrice) * 100, 1)
      : 0;
  const verdict = resolveVerdict(property, deltaPercent);
  const suggestedNegotiationTarget = resolveNegotiationTarget(property, expectedFairPrice, verdict);
  const negotiationArgument = buildNegotiationArgument(
    property,
    neighborhood,
    expectedFairPrice,
    deltaPercent,
    verdict,
    suggestedNegotiationTarget,
  );

  return {
    propertyId: property.id,
    listingPrice: property.price,
    pricePerSqm,
    neighborhoodMedianPerSqm: baselinePerSqm,
    expectedFairPrice,
    verdict,
    deltaPercent,
    suggestedNegotiationTarget,
    negotiationArgument,
    reasoningFactors: factors,
  };
}

function resolveRenovationCost(property: MockRawProperty): number {
  const hasOutdatedVibe = property.vibeTags.some(tag => tag.toLowerCase() === 'outdated-furniture');

  if (hasOutdatedVibe || property.cozyScore <= 4) {
    return property.sqm * 350;
  }

  if (!property.insulated || property.heatingType === 'electric') {
    return property.sqm * 160;
  }

  return 0;
}

export function computeTrueCost(
  property: MockRawProperty,
  neighborhood: CoreModels.Neighborhood,
): CoreModels.TrueCostBreakdown {
  const pricePerSqm = Math.round(property.price / property.sqm);
  const upcomingProjectsSummary =
    neighborhood.upcomingProjects.length > 0
      ? neighborhood.upcomingProjects.join(' • ')
      : 'Zonă urbană stabilă fără șantiere majore anunțate.';

  if (property.mode === 'rent') {
    const heatingRatePerSqm =
      property.heatingType === 'central_own'
        ? 1.35
        : property.heatingType === 'district'
          ? 1.95
          : 3.4;
    const insulationMultiplier = property.insulated ? 1.0 : 1.45;
    const estimatedWinterUtilities = Math.round(
      property.sqm * heatingRatePerSqm * insulationMultiplier + 45,
    );
    const totalMonthlyRentCost = property.price + estimatedWinterUtilities;
    const deposit = property.price;
    const agencyFee = Math.round(property.price * 0.5);
    const upfrontMoveInCost = property.price + deposit + agencyFee;

    return {
      propertyId: property.id,
      mode: property.mode,
      monthlyRent: property.price,
      estimatedWinterUtilities,
      totalMonthlyRentCost,
      deposit,
      agencyFee,
      upfrontMoveInCost,
      pricePerSqm,
      estimatedRenovationCost: 0,
      developmentPotentialScore: neighborhood.developmentPotentialScore,
      upcomingProjectsSummary,
    };
  }

  const estimatedRenovationCost = resolveRenovationCost(property);

  return {
    propertyId: property.id,
    mode: property.mode,
    monthlyRent: 0,
    estimatedWinterUtilities: 0,
    totalMonthlyRentCost: 0,
    deposit: 0,
    agencyFee: 0,
    upfrontMoveInCost: property.price + estimatedRenovationCost,
    pricePerSqm,
    estimatedRenovationCost,
    developmentPotentialScore: neighborhood.developmentPotentialScore,
    upcomingProjectsSummary,
  };
}

export function computeVibeMatchPercent(
  property: MockRawProperty,
  requestedVibeTags?: readonly string[],
): number {
  const baseScore = property.cozyScore * 5 + property.naturalLightScore * 3;
  const hasOutdatedFurniture = property.vibeTags.some(
    tag => tag.toLowerCase() === 'outdated-furniture',
  );

  if (requestedVibeTags === undefined || requestedVibeTags.length === 0) {
    const bonus = hasOutdatedFurniture ? -22 : 15;

    return clamp(baseScore + bonus, 24, 99);
  }

  const matches = requestedVibeTags.filter(requested =>
    property.vibeTags.some(tag => tag.toLowerCase() === requested.toLowerCase()),
  ).length;
  const tagRatioScore = Math.round((matches / requestedVibeTags.length) * 35);
  const penalty = hasOutdatedFurniture ? -25 : 0;

  return clamp(Math.trunc((baseScore * 65) / 80) + tagRatioScore + penalty, 18, 99);
}

export function toPropertyModel(
  property: MockRawProperty,
  neighborhood: CoreModels.Neighborhood,
  fairPrice: CoreModels.FairPriceAnalysis,
  requestedVibeTags?: readonly string[],
): CoreModels.Property {
  return {
    ...property,
    neighborhoodName: neighborhood.name,
    vibeMatchPercent: computeVibeMatchPercent(property, requestedVibeTags),
    fairPriceVerdict: fairPrice.verdict,
    deltaPercent: fairPrice.deltaPercent,
  };
}

export function filterMockProperties(
  filters: CoreModels.PropertyFilters,
): readonly CoreModels.Property[] {
  const trimmedQuery = filters.searchQuery?.trim() ?? '';
  const excludedIds = new Set(filters.excludeIds.map(id => id.toLowerCase()));
  const normalizedQuery = normalizeRomanianText(trimmedQuery);
  const normalizedNeighborhoodId = filters.neighborhoodId?.trim().toLowerCase() ?? '';
  const shouldApplyMaxPrice =
    filters.maxPrice !== null &&
    filters.maxPrice > 0 &&
    !(filters.mode === 'all' && filters.maxPrice <= RENT_SCALE_PRICE_THRESHOLD);

  const excludesOutdatedFurniture = filters.vibeTags.some(tag => {
    const normalized = tag.toLowerCase();

    return normalized === 'cozy' || normalized === 'modern' || normalized === 'scandinavian';
  });

  const results: CoreModels.Property[] = [];

  for (const raw of RAW_PROPERTIES) {
    const neighborhood = findMockNeighborhoodById(raw.neighborhoodId);

    if (neighborhood === undefined) {
      continue;
    }

    if (filters.mode !== 'all' && raw.mode !== filters.mode) {
      continue;
    }

    if (shouldApplyMaxPrice && filters.maxPrice !== null && raw.price > filters.maxPrice) {
      continue;
    }

    if (filters.minSqm !== null && filters.minSqm > 0 && raw.sqm < filters.minSqm) {
      continue;
    }

    if (filters.rooms !== null && filters.rooms > 0) {
      const matchesRooms = filters.rooms === 3 ? raw.rooms >= 3 : raw.rooms === filters.rooms;

      if (!matchesRooms) {
        continue;
      }
    }

    if (
      normalizedNeighborhoodId.length > 0 &&
      raw.neighborhoodId.toLowerCase() !== normalizedNeighborhoodId
    ) {
      continue;
    }

    if (filters.petFriendly && !raw.petFriendly) {
      continue;
    }

    if (filters.centralHeatingOnly && raw.heatingType !== 'central_own') {
      continue;
    }

    if (filters.workFromHomeReady && !raw.workFromHomeReady) {
      continue;
    }

    if (excludedIds.size > 0 && excludedIds.has(raw.id.toLowerCase())) {
      continue;
    }

    if (filters.vibeTags.length > 0) {
      if (
        excludesOutdatedFurniture &&
        raw.vibeTags.some(tag => tag.toLowerCase() === 'outdated-furniture')
      ) {
        continue;
      }

      const matchesAnyTag = filters.vibeTags.some(requested =>
        raw.vibeTags.some(tag => tag.toLowerCase() === requested.toLowerCase()),
      );

      if (!matchesAnyTag) {
        continue;
      }
    }

    if (normalizedQuery.length > 0) {
      const searchableFields = [
        raw.title,
        raw.address,
        neighborhood.name,
        neighborhood.city,
        raw.description,
      ].map(normalizeRomanianText);

      if (!searchableFields.some(field => field.includes(normalizedQuery))) {
        continue;
      }
    }

    const fairPrice = computeFairPrice(raw, neighborhood);
    results.push(toPropertyModel(raw, neighborhood, fairPrice, filters.vibeTags));
  }

  results.sort((left, right) => {
    if (right.vibeMatchPercent !== left.vibeMatchPercent) {
      return right.vibeMatchPercent - left.vibeMatchPercent;
    }

    return left.deltaPercent - right.deltaPercent;
  });

  return results;
}

export function buildMockPropertyAnalysis(id: string): CoreModels.PropertyAnalysis | null {
  const trimmedId = id.trim();

  if (trimmedId.length === 0) {
    return null;
  }

  const raw = findMockRawPropertyById(trimmedId);

  if (raw === undefined) {
    return null;
  }

  const neighborhood = findMockNeighborhoodById(raw.neighborhoodId);

  if (neighborhood === undefined) {
    return null;
  }

  const fairPrice = computeFairPrice(raw, neighborhood);
  const trueCost = computeTrueCost(raw, neighborhood);

  return {
    property: toPropertyModel(raw, neighborhood, fairPrice),
    neighborhood,
    fairPrice,
    trueCost,
  };
}

export function buildMockPropertyComparison(
  propertyIds: readonly string[],
): CoreModels.PropertyComparison | null {
  const items: CoreModels.PropertyComparisonItem[] = [];

  for (const id of propertyIds) {
    const analysis = buildMockPropertyAnalysis(id);

    if (analysis === null) {
      return null;
    }

    items.push({
      property: analysis.property,
      neighborhood: analysis.neighborhood,
      fairPrice: analysis.fairPrice,
      trueCost: analysis.trueCost,
    });
  }

  const firstItem = items[0];

  if (firstItem === undefined || items.length < 2) {
    return null;
  }

  const bestValue =
    [...items].sort(
      (left, right) => left.fairPrice.deltaPercent - right.fairPrice.deltaPercent,
    )[0] ?? firstItem;

  const lowestTrueCost =
    [...items].sort((left, right) => {
      const leftCost =
        left.property.mode === 'rent'
          ? left.trueCost.totalMonthlyRentCost
          : left.trueCost.upfrontMoveInCost;
      const rightCost =
        right.property.mode === 'rent'
          ? right.trueCost.totalMonthlyRentCost
          : right.trueCost.upfrontMoveInCost;

      return leftCost - rightCost;
    })[0] ?? firstItem;

  const coziest =
    [...items].sort((left, right) => {
      if (right.property.cozyScore !== left.property.cozyScore) {
        return right.property.cozyScore - left.property.cozyScore;
      }

      return right.property.naturalLightScore - left.property.naturalLightScore;
    })[0] ?? firstItem;

  const bestDelta =
    bestValue.fairPrice.deltaPercent > 0
      ? `+${bestValue.fairPrice.deltaPercent.toFixed(1)}`
      : bestValue.fairPrice.deltaPercent.toFixed(1);

  const summary =
    `Cel mai bun raport preț/piață: ${bestValue.property.title} (${bestDelta}%). ` +
    `Cel mai cozy: ${coziest.property.title} (${coziest.property.cozyScore}/10).`;

  return {
    items,
    bestValuePropertyId: bestValue.property.id,
    lowestTrueCostPropertyId: lowestTrueCost.property.id,
    coziestPropertyId: coziest.property.id,
    summary,
  };
}
