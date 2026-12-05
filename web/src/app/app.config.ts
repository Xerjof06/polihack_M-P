import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { HttpAgent } from '@ag-ui/client';
import { provideCopilotKit } from '@copilotkit/angular';
import { ROUTES } from '@App/app.routes';
import { environment } from '@Core/config/environment';
import { CoreConstants } from '@Core/constants';
import { CnHealthApiService } from '@Core/services/health-api.service';
import { CnMockHealthApiService } from '@Core/services/mocks/mock-health-api.service';

export const APP_CONFIG: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(),
    provideRouter(ROUTES),
    ...(environment.useMocks
      ? [{ provide: CnHealthApiService, useClass: CnMockHealthApiService }]
      : []),
    provideCopilotKit({
      selfManagedAgents: {
        default: new HttpAgent({
          url: CoreConstants.API_ENDPOINTS.AgentAgUi,
        }),
      },
      enableInspector: false,
    }),
  ],
};
