import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { CnBaseApiService } from '@Core/services/base-api.service';

@Injectable({ providedIn: 'root' })
export class CnViewingsApiService extends CnBaseApiService {
  public getViewings(): Observable<readonly CoreModels.ViewingRequest[]> {
    return this.http.get<readonly CoreModels.ViewingRequest[]>(
      CoreConstants.API_ENDPOINTS.Viewings,
    );
  }

  public createViewing(
    payload: CoreModels.CreateViewingRequest,
  ): Observable<CoreModels.ViewingRequest> {
    return this.http.post<CoreModels.ViewingRequest>(CoreConstants.API_ENDPOINTS.Viewings, payload);
  }
}
