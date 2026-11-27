import { environment } from '@Core/config/environment';

export const API_ENDPOINTS = {
  Health: `${environment.apiUrl}/health`,
  Analyze: `${environment.apiUrl}/ai/analyze`,
  Vehicles: `${environment.apiUrl}/telemetry/vehicles`,
  Knowledge: `${environment.apiUrl}/telemetry/knowledge`,
} as const;

export const SAMPLE_MOCK_URL = '/mocks/sample-response.json';

export const CORRELATION_ID_HEADER = 'X-Correlation-Id';
export const CONTENT_TYPE_HEADER = 'Content-Type';
export const PROBLEM_JSON_MEDIA_TYPE = 'application/problem+json';
export const ERROR_CODE_PATTERN = /^[a-z0-9]+(-[a-z0-9]+)*$/;

export const GENERAL_ERROR_MESSAGE =
  'A apărut o eroare la comunicarea cu backend-ul BMW ConnectedDrive.';

export const ERROR_CODE_MESSAGES: Record<string, string> = {
  'invalid-request': 'Cererea de diagnoză este invalidă. Verifică simptomul introdus.',
  'unreadable-body': 'Corpul cererii nu a putut fi interpretat de server.',
  'vehicle-not-found': 'Profilul vehiculului selectat nu există în telemetria CarData.',
};

export const DATA_MODE = {
  Mock: 'LOCAL MOCK (Offline)',
  Live: 'LIVE C# BACKEND',
} as const;
