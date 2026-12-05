import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CnMockPropertiesApiService } from '@App/features/explore/services/mock-properties-api.service';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { CnErrorHandlerService } from '@Core/services/error-handler.service';
import { CnBaseMockApiService, MOCK_LATENCY_MS } from '@Core/services/mocks/base-mock-api.service';

function createFilters(
  overrides: Partial<CoreModels.PropertyFilters> = {},
): CoreModels.PropertyFilters {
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
    excludeIds: [],
    searchQuery: null,
    ...overrides,
  };
}

describe('CnMockPropertiesApiService', () => {
  let service: CnMockPropertiesApiService;
  let errorHandler: CnErrorHandlerService;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [CnMockPropertiesApiService],
    });
    service = TestBed.inject(CnMockPropertiesApiService);
    errorHandler = TestBed.inject(CnErrorHandlerService);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function resolveAsync<T>(observable: ReturnType<typeof firstValueFrom<T>>): Promise<T> {
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);

    return observable;
  }

  it('AC-CN-01-2: loads Cluj listings with unique local images per property, Romanian descriptions, houses, fallback test item, and resolved neighborhoodName', async () => {
    expect(service).toBeInstanceOf(CnBaseMockApiService);

    const neighborhoodsPromise = firstValueFrom(service.getNeighborhoods());
    const neighborhoods = await resolveAsync(neighborhoodsPromise);
    const neighborhoodMap = new Map(neighborhoods.map(n => [n.id, n.name]));

    const listingsPromise = firstValueFrom(service.searchProperties(createFilters()));
    const listings = await resolveAsync(listingsPromise);

    expect(listings.length).toBeGreaterThanOrEqual(12);

    const usedImagePaths = new Set<string>();

    for (const item of listings) {
      expect(item.images.length).toBeGreaterThan(0);
      expect(item.images.every(url => url.startsWith('/images/properties/'))).toBe(true);

      for (const imagePath of item.images) {
        expect(usedImagePaths.has(imagePath)).toBe(false);
        usedImagePaths.add(imagePath);
      }

      expect(item.description.trim().length).toBeGreaterThan(10);
      if (!item.vibeTags.includes('house')) {
        expect(item.description).toMatch(/geam la baie|baie cu geam|baie fără geam/i);
      }
      expect(item.price).toBeGreaterThan(0);
      expect(item.sqm).toBeGreaterThan(0);
      expect(item.rooms).toBeGreaterThanOrEqual(1);
      expect(item.floor).toBeGreaterThanOrEqual(0);
      expect(item.totalFloors).toBeGreaterThanOrEqual(item.floor);

      const expectedNeighborhoodName = neighborhoodMap.get(item.neighborhoodId);
      expect(expectedNeighborhoodName).toBeDefined();
      expect(item.neighborhoodName).toBe(expectedNeighborhoodName);
      expect(item.neighborhoodName).not.toBe(item.neighborhoodId);
    }

    expect(listings.some(p => p.title.includes('Str. Napoca') && p.price === 650)).toBe(true);
    expect(listings.some(p => p.title.includes('Calea Florești') && p.price === 148000)).toBe(true);
    expect(listings.some(p => p.title.includes('Str. Observatorului') && p.price === 420)).toBe(
      true,
    );
    expect(listings.some(p => p.title.includes('Str. Albini') && p.price === 620)).toBe(true);
    expect(listings.some(p => p.title.includes('Str. Unirii') && p.price === 580)).toBe(true);
    expect(
      listings.filter(p => p.title.toLowerCase().includes('casă')).length,
    ).toBeGreaterThanOrEqual(2);
    expect(
      listings.some(p => p.images.includes('/images/properties/missing-photo-fallback.jpg')),
    ).toBe(true);
  });

  it('AC-CN-01-3: filters accurately by mode, rooms (1, 2, 3+), neighborhoodId, maxPrice, excludeIds, and amenity flags', async () => {
    const rentListings = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ mode: 'rent' }))),
    );
    expect(rentListings.length).toBeGreaterThan(0);
    expect(rentListings.every(p => p.mode === 'rent')).toBe(true);

    const buyListings = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ mode: 'buy' }))),
    );
    expect(buyListings.length).toBeGreaterThan(0);
    expect(buyListings.every(p => p.mode === 'buy')).toBe(true);

    const oneRoomListings = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ rooms: 1 }))),
    );
    expect(oneRoomListings.length).toBeGreaterThan(0);
    expect(oneRoomListings.every(p => p.rooms === 1)).toBe(true);

    const twoRoomListings = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ rooms: 2 }))),
    );
    expect(twoRoomListings.length).toBeGreaterThan(0);
    expect(twoRoomListings.every(p => p.rooms === 2)).toBe(true);

    const threePlusListings = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ rooms: 3 }))),
    );
    expect(threePlusListings.length).toBeGreaterThan(0);
    expect(threePlusListings.every(p => p.rooms >= 3)).toBe(true);
    expect(threePlusListings.some(p => p.rooms >= 4)).toBe(true);

    const gheorgheniBudgetListings = await resolveAsync(
      firstValueFrom(
        service.searchProperties(
          createFilters({
            mode: 'rent',
            neighborhoodId: 'gheorgheni',
            maxPrice: 620,
            excludeIds: ['prop-cj-01'],
            centralHeatingOnly: true,
            petFriendly: true,
          }),
        ),
      ),
    );
    expect(gheorgheniBudgetListings.length).toBeGreaterThan(0);
    expect(
      gheorgheniBudgetListings.every(
        p =>
          p.mode === 'rent' &&
          p.neighborhoodId === 'gheorgheni' &&
          p.price <= 620 &&
          p.id !== 'prop-cj-01' &&
          p.heatingType === 'central_own' &&
          p.petFriendly,
      ),
    ).toBe(true);

    const wfhListings = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ workFromHomeReady: true }))),
    );
    expect(wfhListings.length).toBeGreaterThan(0);
    expect(wfhListings.every(p => p.workFromHomeReady)).toBe(true);
  });

  it('AC-CN-01-4: matches searchQuery case-insensitively and diacritic-insensitively across title, address, neighborhoodName, and description', async () => {
    const manasturResults = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ searchQuery: 'manastur' }))),
    );
    expect(manasturResults.length).toBeGreaterThan(0);
    expect(manasturResults.some(p => p.neighborhoodName === 'Mănăștur')).toBe(true);

    const florestiResults = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ searchQuery: 'FLORESTI' }))),
    );
    expect(florestiResults.length).toBeGreaterThan(0);
    expect(florestiResults.some(p => p.address.includes('Calea Florești'))).toBe(true);

    const fagetResults = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ searchQuery: 'fagetului' }))),
    );
    expect(fagetResults.length).toBeGreaterThan(0);
    expect(fagetResults.some(p => p.title.includes('Str. Făgetului'))).toBe(true);

    const clujResults = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ searchQuery: 'cluj' }))),
    );
    expect(clujResults.length).toBeGreaterThanOrEqual(30);
    expect(clujResults.some(p => p.vibeTags.includes('house'))).toBe(true);
    expect(clujResults.some(p => p.mode === 'rent')).toBe(true);
    expect(clujResults.some(p => p.mode === 'buy')).toBe(true);

    for (const cityQuery of ['bucuresti', 'Brașov', 'timisoara', 'Sibiu', 'iasi']) {
      const cityResults = await resolveAsync(
        firstValueFrom(service.searchProperties(createFilters({ searchQuery: cityQuery }))),
      );
      expect(cityResults.length).toBeGreaterThanOrEqual(2);
      expect(cityResults.some(p => p.mode === 'rent')).toBe(true);
      expect(cityResults.some(p => p.mode === 'buy')).toBe(true);
    }
  });

  it('AC-CN-01-5: returns both rent and buy listings in mode "all" even when a rent-scale default maxPrice is set', async () => {
    const withDefaultRentCap = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ mode: 'all', maxPrice: 1200 }))),
    );
    expect(withDefaultRentCap.some(p => p.mode === 'rent')).toBe(true);
    expect(withDefaultRentCap.some(p => p.mode === 'buy')).toBe(true);

    const withNullMaxPrice = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ mode: 'all', maxPrice: null }))),
    );
    expect(withNullMaxPrice.length).toBe(withDefaultRentCap.length);

    const withBuyScaleCap = await resolveAsync(
      firstValueFrom(service.searchProperties(createFilters({ mode: 'all', maxPrice: 150000 }))),
    );
    expect(withBuyScaleCap.some(p => p.mode === 'rent')).toBe(true);
    expect(withBuyScaleCap.some(p => p.mode === 'buy')).toBe(true);
    expect(withBuyScaleCap.every(p => p.price <= 150000)).toBe(true);
  });

  it('AC-CN-01-6: returns deterministic PropertyAnalysis for existing IDs and typed property-not-found error for prop-missing', async () => {
    const rentAnalysis = await resolveAsync(
      firstValueFrom(service.getPropertyAnalysis('prop-cj-03')),
    );
    expect(rentAnalysis.property.id).toBe('prop-cj-03');
    expect(rentAnalysis.neighborhood.id).toBe('gheorgheni');
    expect(rentAnalysis.fairPrice.expectedFairPrice).toBeGreaterThan(0);
    expect(rentAnalysis.fairPrice.reasoningFactors.length).toBeGreaterThan(0);
    expect(rentAnalysis.trueCost.totalMonthlyRentCost).toBeGreaterThan(rentAnalysis.property.price);

    const buyAnalysis = await resolveAsync(
      firstValueFrom(service.getPropertyAnalysis('prop-cj-30')),
    );
    expect(buyAnalysis.property.id).toBe('prop-cj-30');
    expect(buyAnalysis.neighborhood.name).toBe('Mănăștur');
    expect(buyAnalysis.trueCost.mode).toBe('buy');
    expect(buyAnalysis.trueCost.pricePerSqm).toBeGreaterThan(0);

    let capturedError: unknown = null;
    const subscription = service.getPropertyAnalysis('prop-missing').subscribe({
      error: (err: unknown) => {
        capturedError = err;
      },
    });
    expect(capturedError).toBeNull();

    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    subscription.unsubscribe();

    expect(capturedError).toBeInstanceOf(HttpErrorResponse);
    expect(errorHandler.readErrorCode(capturedError)).toBe('property-not-found');
    expect(errorHandler.handleError(capturedError)).toBe(
      CoreConstants.ERROR_CODE_MESSAGES['property-not-found'],
    );
  });

  it('AC-CN-01-7: compares 2-3 properties deterministically and fails with invalid-comparison-count for 0, 1, or 4 IDs', async () => {
    const twoComparison = await resolveAsync(
      firstValueFrom(service.compareProperties(['prop-cj-01', 'prop-cj-02'])),
    );
    expect(twoComparison.items.length).toBe(2);
    expect(twoComparison.bestValuePropertyId).toBeTruthy();
    expect(twoComparison.lowestTrueCostPropertyId).toBeTruthy();
    expect(twoComparison.coziestPropertyId).toBeTruthy();
    expect(twoComparison.summary.length).toBeGreaterThan(10);

    const threeComparison = await resolveAsync(
      firstValueFrom(service.compareProperties(['prop-cj-01', 'prop-cj-02', 'prop-cj-03'])),
    );
    expect(threeComparison.items.length).toBe(3);

    for (const invalidIds of [
      [],
      ['prop-cj-01'],
      ['prop-cj-01', 'prop-cj-02', 'prop-cj-03', 'prop-cj-04'],
    ]) {
      let capturedError: unknown = null;
      const sub = service.compareProperties(invalidIds).subscribe({
        error: (err: unknown) => {
          capturedError = err;
        },
      });
      await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
      sub.unsubscribe();

      expect(capturedError).toBeInstanceOf(HttpErrorResponse);
      expect((capturedError as HttpErrorResponse).status).toBe(HttpStatusCode.UnprocessableEntity);
      expect(errorHandler.readErrorCode(capturedError)).toBe('invalid-comparison-count');
    }
  });

  it('AC-CN-01-9: emits an async Observable error for searchQuery "__error__" without throwing synchronously', async () => {
    let capturedError: unknown = null;
    let emittedNext = false;

    const observable = service.searchProperties(createFilters({ searchQuery: '__error__' }));
    const sub = observable.subscribe({
      next: () => {
        emittedNext = true;
      },
      error: (err: unknown) => {
        capturedError = err;
      },
    });

    expect(emittedNext).toBe(false);
    expect(capturedError).toBeNull();

    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    sub.unsubscribe();

    expect(emittedNext).toBe(false);
    expect(capturedError).toBeInstanceOf(HttpErrorResponse);
    expect(errorHandler.handleError(capturedError)).toBe(CoreConstants.GENERAL_ERROR_MESSAGE);
  });
});
