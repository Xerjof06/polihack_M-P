import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import type { CoreModels } from '@Core/models';

export const PLACEHOLDER_PROPERTY_IMAGE = '/images/properties/placeholder.jpg';

const CURATED_HIGHLIGHTS: readonly string[] = [
  'Mobilat modern',
  'Renovat recent',
  'Aproape de parc',
  'Centrală proprie',
];

export function formatListingPrice(price: number, mode: CoreModels.ListingMode): string {
  const formatted = formatEurAmount(price);

  return mode === 'rent' ? `${formatted} €/lună` : `${formatted} €`;
}

export function formatFloorLabel(floor: number): string {
  return floor === 0 ? 'Parter' : `Etaj ${floor}`;
}

export function resolveKeyFeature(property: CoreModels.Property): string {
  const lowerDescription = property.description.toLowerCase();

  for (const highlight of CURATED_HIGHLIGHTS) {
    if (lowerDescription.includes(highlight.toLowerCase())) {
      return highlight;
    }
  }

  if (property.vibeTags.some(tag => tag.toLowerCase() === 'outdated-furniture')) {
    return 'Necesită renovare';
  }

  switch (property.heatingType) {
    case 'central_own':
      return 'Centrală proprie';
    case 'district':
      return 'Termoficare';
    case 'electric':
      return 'Încălzire electrică';
  }
}

export function formatPropertyMetadata(property: CoreModels.Property): string {
  return [
    property.neighborhoodName,
    `${property.sqm} mp`,
    formatFloorLabel(property.floor),
    resolveKeyFeature(property),
  ].join(' · ');
}
