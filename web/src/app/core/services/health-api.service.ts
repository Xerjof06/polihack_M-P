import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { BmwBaseApiService } from '@Core/services/base-api.service';

@Injectable({ providedIn: 'root' })
export class BmwHealthApiService extends BmwBaseApiService {
  public checkHealth(): Observable<CoreModels.HealthStatusResponse> {
    return this.http.get<CoreModels.HealthStatusResponse>(CoreConstants.API_ENDPOINTS.Health);
  }
}
