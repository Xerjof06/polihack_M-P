import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter } from '@angular/router';
import { ROUTES } from '@App/app.routes';
import { correlationIdInterceptor } from '@Core/interceptors/correlation-id.interceptor';

export const APP_CONFIG: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([correlationIdInterceptor])),
    provideRouter(ROUTES),
  ],
};
