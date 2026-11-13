import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, catchError, of } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AiAnalysisRequest, AiAnalysisResponse } from '../models/api.models';

@Injectable({ providedIn: 'root' })
export class BaseApiService {
  private http = inject(HttpClient);

  // Permitem comutarea intre Mock local si Backend C# direct din interfata in timpul dezvoltarii
  public useMockMode = signal<boolean>(environment.useMocks);

  public analyzeScenario(request: AiAnalysisRequest): Observable<AiAnalysisResponse> {
    if (this.useMockMode()) {
      return this.http.get<AiAnalysisResponse>('/assets/mocks/sample-response.json');
    }

    return this.http
      .post<AiAnalysisResponse>(`${environment.apiUrl}/ai/analyze`, request)
      .pipe(
        catchError((err) => {
          console.warn('Eroare conexiune Backend C#. Se comuta automat pe Mock-ul local:', err);
          return this.http.get<AiAnalysisResponse>('/assets/mocks/sample-response.json');
        })
      );
  }
}
