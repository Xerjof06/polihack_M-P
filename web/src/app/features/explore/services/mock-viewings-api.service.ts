import { HttpStatusCode } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, of } from 'rxjs';
import { findMockRawPropertyById } from '@App/features/explore/helpers/mock-dataset.helper';
import type { CoreModels } from '@Core/models';
import { CnBaseMockApiService } from '@Core/services/mocks/base-mock-api.service';
import type { CnViewingsApiService } from '@Core/services/viewings-api.service';

@Injectable()
export class CnMockViewingsApiService
  extends CnBaseMockApiService
  implements Pick<CnViewingsApiService, 'getViewings' | 'createViewing'>
{
  private _viewings: CoreModels.ViewingRequest[] = [];
  private _nextSequence = 1;

  public getViewings(): Observable<readonly CoreModels.ViewingRequest[]> {
    return this.deferResponse(() => of([...this._viewings]));
  }

  public createViewing(
    payload: CoreModels.CreateViewingRequest,
  ): Observable<CoreModels.ViewingRequest> {
    return this.deferResponse(() => {
      const property = findMockRawPropertyById(payload.propertyId);

      if (property === undefined) {
        return this.failWithProblem('property-not-found', HttpStatusCode.UnprocessableEntity, {
          propertyId: ['property-not-found'],
        });
      }

      if (payload.proposedPrice !== null && payload.proposedPrice <= 0) {
        return this.failWithProblem('invalid-request', HttpStatusCode.BadRequest, {
          proposedPrice: ['invalid-value'],
        });
      }

      const created: CoreModels.ViewingRequest = {
        id: `viewing-mock-${this._nextSequence++}`,
        propertyId: property.id,
        propertyTitle: property.title,
        userId: payload.userId.trim(),
        proposedDateTime: payload.proposedDateTime,
        proposedPrice: payload.proposedPrice,
        messageToOwner: payload.messageToOwner.trim(),
        status: 'confirmed',
        createdAt: new Date().toISOString(),
      };

      this._viewings = [created, ...this._viewings];

      return of(created);
    });
  }
}
