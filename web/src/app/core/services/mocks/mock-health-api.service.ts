import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import type { CoreModels } from '@Core/models';
import type { CnHealthApiService } from '@Core/services/health-api.service';
import { CnBaseMockApiService } from '@Core/services/mocks/base-mock-api.service';

@Injectable()
export class CnMockHealthApiService
  extends CnBaseMockApiService
  implements Pick<CnHealthApiService, 'checkHealth'>
{
  public checkHealth(): Observable<CoreModels.HealthStatusResponse> {
    return this.respond<CoreModels.HealthStatusResponse>({
      status: 'Healthy',
      service: 'CozyNest.MockApi',
      checks: {
        database: 'MockInMemory',
      },
      timestamp: new Date().toISOString(),
    });
  }
}
