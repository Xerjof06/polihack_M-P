import { HttpStatusCode } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';
import {
  ERROR_TRIGGER_QUERY,
  RENT_SCALE_PRICE_THRESHOLD,
  computeFairPrice,
  computeTrueCost,
  findMockNeighborhoodById,
  findMockRawPropertyById,
  getMockNeighborhoods,
  getMockRawProperties,
  normalizeRomanianText,
  toPropertyModel,
} from '@App/features/explore/helpers/mock-dataset.helper';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { CnBaseMockApiService } from '@Core/services/mocks/base-mock-api.service';
import type { CnPropertiesApiService } from '@Core/services/properties-api.service';

@Injectable()
export class CnMockPropertiesApiService
  extends CnBaseMockApiService
  implements
    Pick<
      CnPropertiesApiService,
      'searchProperties' | 'getPropertyAnalysis' | 'compareProperties' | 'getNeighborhoods'
    >
{
  public searchProperties(
    filters: CoreModels.PropertyFilters,
  ): Observable<readonly CoreModels.Property[]> {
    const trimmedQuery = filters.searchQuery?.trim() ?? '';

    if (trimmedQuery.toLowerCase() === ERROR_TRIGGER_QUERY) {
      return this.deferResponse(() =>
        this.failWithNetworkError(CoreConstants.API_ENDPOINTS.Properties),
      );
    }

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

    for (const raw of getMockRawProperties()) {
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
        const searchableFields = [raw.title, raw.address, neighborhood.name, raw.description].map(
          normalizeRomanianText,
        );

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

    return this.respond(results);
  }

  public getPropertyAnalysis(id: string): Observable<CoreModels.PropertyAnalysis> {
    return this.deferResponse(() => {
      const analysis = this.buildAnalysisSync(id);

      if (analysis === null) {
        return this.failWithProblem('property-not-found');
      }

      return of(analysis);
    });
  }

  public compareProperties(
    propertyIds: readonly string[],
  ): Observable<CoreModels.PropertyComparison> {
    return this.deferResponse(() => {
      const seen = new Set<string>();
      const uniqueIds: string[] = [];

      for (const rawId of propertyIds) {
        const trimmed = rawId.trim();
        const key = trimmed.toLowerCase();

        if (trimmed.length > 0 && !seen.has(key)) {
          seen.add(key);
          uniqueIds.push(trimmed);
        }
      }

      if (uniqueIds.length < 2 || uniqueIds.length > 3) {
        return this.failWithProblem(
          'invalid-comparison-count',
          HttpStatusCode.UnprocessableEntity,
          {
            propertyIds: ['invalid-comparison-count'],
          },
        );
      }

      const items: CoreModels.PropertyComparisonItem[] = [];

      for (const id of uniqueIds) {
        const analysis = this.buildAnalysisSync(id);

        if (analysis === null) {
          return this.failWithProblem('property-not-found');
        }

        items.push({
          property: analysis.property,
          neighborhood: analysis.neighborhood,
          fairPrice: analysis.fairPrice,
          trueCost: analysis.trueCost,
        });
      }

      const firstItem = items[0];

      if (firstItem === undefined) {
        return this.failWithProblem('invalid-comparison-count', HttpStatusCode.UnprocessableEntity);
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

      return of<CoreModels.PropertyComparison>({
        items,
        bestValuePropertyId: bestValue.property.id,
        lowestTrueCostPropertyId: lowestTrueCost.property.id,
        coziestPropertyId: coziest.property.id,
        summary,
      });
    });
  }

  public getNeighborhoods(): Observable<readonly CoreModels.Neighborhood[]> {
    return this.respond(getMockNeighborhoods());
  }

  private buildAnalysisSync(id: string): CoreModels.PropertyAnalysis | null {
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
}
