import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { CnBaseApiService } from '@Core/services/base-api.service';

@Injectable({ providedIn: 'root' })
export class CnHealthApiService extends CnBaseApiService {
  public checkHealth(): Observable<CoreModels.HealthStatusResponse> {
    return this.http.get<CoreModels.HealthStatusResponse>(CoreConstants.API_ENDPOINTS.Health);
  }
}
