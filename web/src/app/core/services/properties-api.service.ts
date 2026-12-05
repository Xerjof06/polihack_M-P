import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { CnBaseApiService } from '@Core/services/base-api.service';

@Injectable({ providedIn: 'root' })
export class CnPropertiesApiService extends CnBaseApiService {
  public searchProperties(
    filters: CoreModels.PropertyFilters,
  ): Observable<readonly CoreModels.Property[]> {
    let params = new HttpParams().set('mode', filters.mode);

    if (filters.minPrice !== undefined && filters.minPrice !== null) {
      params = params.set('minPrice', String(filters.minPrice));
    }

    if (filters.maxPrice !== null) {
      params = params.set('maxPrice', String(filters.maxPrice));
    }

    if (filters.minSqm !== null) {
      params = params.set('minSqm', String(filters.minSqm));
    }

    if (filters.rooms !== null) {
      params = params.set('rooms', String(filters.rooms));
    }

    if (filters.neighborhoodId !== null && filters.neighborhoodId.length > 0) {
      params = params.set('neighborhoodId', filters.neighborhoodId);
    }

    if (filters.vibeTags.length > 0) {
      params = params.set('vibeTags', filters.vibeTags.join(','));
    }

    if (filters.petFriendly) {
      params = params.set('petFriendly', 'true');
    }

    if (filters.centralHeatingOnly) {
      params = params.set('centralHeatingOnly', 'true');
    }

    if (filters.workFromHomeReady) {
      params = params.set('workFromHomeReady', 'true');
    }

    if (filters.excludeIds.length > 0) {
      params = params.set('excludeIds', filters.excludeIds.join(','));
    }

    if (filters.searchQuery !== null && filters.searchQuery.trim().length > 0) {
      params = params.set('searchQuery', filters.searchQuery.trim());
    }

    if (filters.bathroomWindowOnly) {
      params = params.set('bathroomWindowOnly', 'true');
    }

    if (filters.limit !== undefined && filters.limit !== null && filters.limit > 0) {
      params = params.set('limit', String(filters.limit));
    }

    if (
      filters.sortBy !== undefined &&
      filters.sortBy !== null &&
      filters.sortBy.trim().length > 0
    ) {
      params = params.set('sortBy', filters.sortBy.trim());
    }

    return this.http.get<readonly CoreModels.Property[]>(CoreConstants.API_ENDPOINTS.Properties, {
      params,
    });
  }

  public getPropertyAnalysis(id: string): Observable<CoreModels.PropertyAnalysis> {
    return this.http.get<CoreModels.PropertyAnalysis>(
      `${CoreConstants.API_ENDPOINTS.Properties}/${encodeURIComponent(id)}/analysis`,
    );
  }

  public compareProperties(
    propertyIds: readonly string[],
  ): Observable<CoreModels.PropertyComparison> {
    return this.http.post<CoreModels.PropertyComparison>(
      CoreConstants.API_ENDPOINTS.PropertyCompare,
      { propertyIds },
    );
  }

  public getNeighborhoods(): Observable<readonly CoreModels.Neighborhood[]> {
    return this.http.get<readonly CoreModels.Neighborhood[]>(
      CoreConstants.API_ENDPOINTS.Neighborhoods,
    );
  }
}
