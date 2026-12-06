import { HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { CnBaseApiService } from '@Core/services/base-api.service';

@Injectable({ providedIn: 'root' })
export class CnLeadsApiService extends CnBaseApiService {
  public getLeads(
    status?: CoreModels.LeadStatus | 'all',
  ): Observable<readonly CoreModels.PreQualifiedLead[]> {
    let params = new HttpParams();

    if (status !== undefined && status !== 'all') {
      params = params.set('status', status);
    }

    return this.http.get<readonly CoreModels.PreQualifiedLead[]>(
      CoreConstants.API_ENDPOINTS.Leads,
      { params },
    );
  }

  public createLead(
    request: CoreModels.CreateLeadRequest,
  ): Observable<CoreModels.PreQualifiedLead> {
    return this.http.post<CoreModels.PreQualifiedLead>(CoreConstants.API_ENDPOINTS.Leads, request);
  }

  public updateLeadStatus(
    id: string,
    status: CoreModels.LeadStatus,
  ): Observable<CoreModels.PreQualifiedLead> {
    return this.http.patch<CoreModels.PreQualifiedLead>(
      `${CoreConstants.API_ENDPOINTS.Leads}/${encodeURIComponent(id)}/status`,
      { status },
    );
  }
}
