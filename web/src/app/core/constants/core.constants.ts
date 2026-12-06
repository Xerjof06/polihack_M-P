import { environment } from '@Core/config/environment';

export const API_ENDPOINTS = {
  Health: `${environment.apiUrl}/health`,
  Properties: `${environment.apiUrl}/properties`,
  PropertyCompare: `${environment.apiUrl}/properties/compare`,
  Neighborhoods: `${environment.apiUrl}/neighborhoods`,
  Leads: `${environment.apiUrl}/leads`,
  AgentAgUi: `${environment.apiUrl}/agent/ag-ui`,
} as const;

export const CONTENT_TYPE_HEADER = 'Content-Type';
export const PROBLEM_JSON_MEDIA_TYPE = 'application/problem+json';
export const ERROR_CODE_PATTERN = /^[a-z0-9]+(-[a-z0-9]+)*$/;

export const GENERAL_ERROR_MESSAGE = 'A apărut o eroare la comunicarea cu serverul CozyNest.';

export const ERROR_CODE_MESSAGES: Record<string, string> = {
  'invalid-request': 'Cererea introdusă este invalidă. Verifică datele completate.',
  'unreadable-body': 'Corpul cererii nu a putut fi interpretat de server.',
  'property-not-found': 'Proprietatea selectată nu mai este disponibilă.',
  'neighborhood-not-found': 'Cartierul selectat nu a fost găsit.',
  'invalid-comparison-count': 'Selectează între 2 și 3 proprietăți pentru comparație.',
  'lead-not-found': 'Lead-ul selectat nu a fost găsit.',
  'contact-required': 'Introdu cel puțin un număr de telefon sau o adresă de email.',
  'consent-required':
    'Este necesar acordul pentru a trimite preferințele și conversația către agent.',
  'invalid-lead-status': 'Statusul selectat pentru lead nu este valid.',
};
