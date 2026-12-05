import { HttpStatusCode } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';
import {
  ERROR_TRIGGER_QUERY,
  buildMockPropertyAnalysis,
  filterMockProperties,
  getMockNeighborhoods,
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

    return this.respond(filterMockProperties(filters));
  }

  public getPropertyAnalysis(id: string): Observable<CoreModels.PropertyAnalysis> {
    return this.deferResponse(() => {
      const analysis = buildMockPropertyAnalysis(id);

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
        const analysis = buildMockPropertyAnalysis(id);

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
}
