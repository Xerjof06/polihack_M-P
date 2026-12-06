import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { HttpAgent } from '@ag-ui/client';
import { provideCopilotKit } from '@copilotkit/angular';
import { ROUTES } from '@App/app.routes';
import { environment } from '@Core/config/environment';
import { CoreConstants } from '@Core/constants';
import { CnHealthApiService } from '@Core/services/health-api.service';
import { CnLeadsApiService } from '@Core/services/leads-api.service';
import { CnMockAgUiAgent } from '@Core/services/mocks/mock-ag-ui.agent';
import { CnMockHealthApiService } from '@Core/services/mocks/mock-health-api.service';
import { CnMockLeadsApiService } from '@Core/services/mocks/mock-leads-api.service';

export const APP_CONFIG: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(),
    provideRouter(ROUTES),
    ...(environment.useMocks
      ? [
          { provide: CnHealthApiService, useClass: CnMockHealthApiService },
          { provide: CnLeadsApiService, useClass: CnMockLeadsApiService },
        ]
      : []),
    provideCopilotKit({
      selfManagedAgents: {
        default: environment.useMocks
          ? new CnMockAgUiAgent({ agentId: 'default' })
          : new HttpAgent({
              url: CoreConstants.API_ENDPOINTS.AgentAgUi,
            }),
      },
      enableInspector: false,
    }),
  ],
};
