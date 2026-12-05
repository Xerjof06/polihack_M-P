import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { HttpAgent } from '@ag-ui/client';
import { provideCopilotKit } from '@copilotkit/angular';
import { ROUTES } from '@App/app.routes';
import { CoreConstants } from '@Core/constants';

export const APP_CONFIG: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(),
    provideRouter(ROUTES),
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
