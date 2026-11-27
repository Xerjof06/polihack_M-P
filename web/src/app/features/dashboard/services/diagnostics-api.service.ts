import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { BmwBaseApiService } from '@Core/services/base-api.service';

@Injectable({ providedIn: 'root' })
export class BmwDiagnosticsApiService extends BmwBaseApiService {
  public analyzeScenario(
    request: CoreModels.AiAnalysisRequest,
  ): Observable<CoreModels.AiAnalysisResponse> {
    return this.http.post<CoreModels.AiAnalysisResponse>(
      CoreConstants.API_ENDPOINTS.Analyze,
      request,
    );
  }

  public loadSampleMock(): Observable<CoreModels.AiAnalysisResponse> {
    return this.http.get<CoreModels.AiAnalysisResponse>(CoreConstants.SAMPLE_MOCK_URL);
  }
}
