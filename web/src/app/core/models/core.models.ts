export type ListingMode = 'rent' | 'buy';

export type ListingFilterMode = 'all' | ListingMode;

export type HeatingType = 'central_own' | 'district' | 'electric';

export type FairPriceVerdict =
  'great_deal' | 'fair' | 'slightly_overpriced' | 'overpriced' | 'suspicious_red_flags';

export type ViewingStatus = 'pending_approval' | 'confirmed' | 'cancelled';

export type ActiveWorkspaceView = 'grid' | 'detail' | 'compare';

export interface Neighborhood {
  readonly id: string;
  readonly name: string;
  readonly city: string;
  readonly avgRentPerSqm: number;
  readonly avgBuyPerSqm: number;
  readonly developmentPotentialScore: number;
  readonly quietnessScore: number;
  readonly transitScore: number;
  readonly upcomingProjects: readonly string[];
}

export interface Property {
  readonly id: string;
  readonly title: string;
  readonly mode: ListingMode;
  readonly price: number;
  readonly sqm: number;
  readonly rooms: number;
  readonly floor: number;
  readonly totalFloors: number;
  readonly hasElevator: boolean;
  readonly buildYear: number;
  readonly neighborhoodId: string;
  readonly neighborhoodName: string;
  readonly address: string;
  readonly lat: number;
  readonly lng: number;
  readonly heatingType: HeatingType;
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
  readonly vibeMatchPercent: number;
  readonly fairPriceVerdict: FairPriceVerdict;
  readonly deltaPercent: number;
}

export interface ViewingRequest {
  readonly id: string;
  readonly propertyId: string;
  readonly propertyTitle: string;
  readonly userId: string;
  readonly proposedDateTime: string;
  readonly proposedPrice: number | null;
  readonly messageToOwner: string;
  readonly status: ViewingStatus;
  readonly createdAt: string;
}

export interface CreateViewingRequest {
  readonly propertyId: string;
  readonly userId: string;
  readonly proposedDateTime: string;
  readonly proposedPrice: number | null;
  readonly messageToOwner: string;
}

export interface PropertyFilters {
  readonly mode: ListingFilterMode;
  readonly maxPrice: number | null;
  readonly minSqm: number | null;
  readonly rooms: number | null;
  readonly neighborhoodId: string | null;
  readonly vibeTags: readonly string[];
  readonly petFriendly: boolean;
  readonly centralHeatingOnly: boolean;
  readonly workFromHomeReady: boolean;
  readonly excludeIds: readonly string[];
  readonly searchQuery: string | null;
}

export interface FairPriceAnalysis {
  readonly propertyId: string;
  readonly listingPrice: number;
  readonly pricePerSqm: number;
  readonly neighborhoodMedianPerSqm: number;
  readonly expectedFairPrice: number;
  readonly verdict: FairPriceVerdict;
  readonly deltaPercent: number;
  readonly suggestedNegotiationTarget: number;
  readonly negotiationArgument: string;
  readonly reasoningFactors: readonly string[];
}

export interface TrueCostBreakdown {
  readonly propertyId: string;
  readonly mode: ListingMode;
  readonly monthlyRent: number;
  readonly estimatedWinterUtilities: number;
  readonly totalMonthlyRentCost: number;
  readonly deposit: number;
  readonly agencyFee: number;
  readonly upfrontMoveInCost: number;
  readonly pricePerSqm: number;
  readonly estimatedRenovationCost: number;
  readonly developmentPotentialScore: number;
  readonly upcomingProjectsSummary: string;
}

export interface PropertyAnalysis {
  readonly property: Property;
  readonly neighborhood: Neighborhood;
  readonly fairPrice: FairPriceAnalysis;
  readonly trueCost: TrueCostBreakdown;
}

export interface PropertyComparisonItem {
  readonly property: Property;
  readonly neighborhood: Neighborhood;
  readonly fairPrice: FairPriceAnalysis;
  readonly trueCost: TrueCostBreakdown;
}

export interface PropertyComparison {
  readonly items: readonly PropertyComparisonItem[];
  readonly bestValuePropertyId: string;
  readonly lowestTrueCostPropertyId: string;
  readonly coziestPropertyId: string;
  readonly summary: string;
}

export interface QuickChip {
  readonly id: string;
  readonly label: string;
  readonly prompt: string;
  readonly icon: string;
}

export interface ViewingBookingDraft {
  readonly propertyId: string;
  readonly propertyTitle: string;
  readonly listingPrice: number;
  readonly suggestedPrice: number | null;
  readonly proposedDateTime: string;
  readonly messageToOwner: string;
}

export interface RecommendedPropertyItem {
  readonly id: string;
  readonly title: string;
  readonly neighborhoodName: string;
  readonly sqm: number;
  readonly floor: number;
  readonly highlight: string;
  readonly price: number;
  readonly mode: ListingMode;
  readonly imageUrl: string;
}

export interface RecommendedPropertiesCard {
  readonly type: 'RecommendedPropertiesCard';
  readonly heading: string;
  readonly items: readonly RecommendedPropertyItem[];
}

export interface PreferenceOption {
  readonly id: string;
  readonly label: string;
  readonly prompt: string;
}

export interface PreferenceQuestionCard {
  readonly type: 'PreferenceQuestionCard';
  readonly questionId: string;
  readonly question: string;
  readonly options: readonly PreferenceOption[];
}

export type A2UiPayload =
  | { readonly type: 'QuickChips'; readonly chips: readonly QuickChip[] }
  | { readonly type: 'FairPriceCard'; readonly analysis: FairPriceAnalysis }
  | { readonly type: 'TrueCostCard'; readonly breakdown: TrueCostBreakdown }
  | { readonly type: 'PropertyComparator'; readonly comparison: PropertyComparison }
  | { readonly type: 'ViewingConfirmationForm'; readonly draft: ViewingBookingDraft }
  | RecommendedPropertiesCard
  | PreferenceQuestionCard;

export interface CozyNestSharedState {
  readonly mode: ListingFilterMode;
  readonly filters: PropertyFilters;
  readonly listings: readonly Property[];
  readonly favoriteIds: readonly string[];
  readonly rejectedIds: readonly string[];
  readonly selectedPropertyId: string | null;
  readonly comparisonIds: readonly string[];
  readonly activeView: ActiveWorkspaceView;
  readonly scheduledViewings: readonly ViewingRequest[];
  readonly quickChips: readonly QuickChip[];
  readonly activeAnalysis: PropertyAnalysis | null;
  readonly activeComparison: PropertyComparison | null;
  readonly highlightedRedFlagPropertyId: string | null;
  readonly pendingViewingDraft: ViewingBookingDraft | null;
}

export interface HealthStatusResponse {
  readonly status: string;
  readonly service: string;
  readonly checks: {
    readonly database: string;
  };
  readonly timestamp: string;
}

export interface CodedRefusal {
  readonly status: number;
  readonly code: string;
  readonly errors?: Record<string, readonly string[]>;
}
