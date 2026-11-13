export interface AiAnalysisRequest {
  scenarioName: string;
  userInput: string;
  telemetryContext?: Record<string, unknown>;
}

export interface AiActionItem {
  title: string;
  description: string;
  priority: 'HIGH' | 'MEDIUM' | 'LOW';
}

export interface MapPointDto {
  label: string;
  lat: number;
  lng: number;
  category: 'START' | 'STATION' | 'ALERT' | 'DESTINATION';
}

export interface AiAnalysisResponse {
  isFallback: boolean;
  summary: string;
  riskOrEfficiencyLevel: 'OPTIMAL' | 'WARNING' | 'CRITICAL';
  recommendedActions: AiActionItem[];
  mapPoints: MapPointDto[];
}
