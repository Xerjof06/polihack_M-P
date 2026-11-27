import { bootstrapApplication } from '@angular/platform-browser';
import { App } from '@App/app';
import { APP_CONFIG } from '@App/app.config';

const STARTUP_FAILURE_MESSAGE = 'Aplicația nu a putut porni. Reîncarcă pagina.';

function showStartupFailure(error: unknown): void {
  console.error(error);

  const message = document.createElement('p');

  message.setAttribute('role', 'alert');
  message.textContent = STARTUP_FAILURE_MESSAGE;
  document.body.replaceChildren(message);
}

bootstrapApplication(App, APP_CONFIG).catch(showStartupFailure);
