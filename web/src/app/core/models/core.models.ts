export type RiskOrEfficiencyLevel = 'OPTIMAL' | 'WARNING' | 'CRITICAL';

export type ActionPriority = 'HIGH' | 'MEDIUM' | 'LOW';

export type MapPointCategory = 'START' | 'STATION' | 'ALERT' | 'DESTINATION';

export interface AiAnalysisRequest {
  readonly vehicleId: string;
  readonly symptomInput: string;
  readonly scenarioName: string;
}

export interface AiActionItem {
  readonly title: string;
  readonly description: string;
  readonly priority: ActionPriority;
}

export interface MapPointDto {
  readonly label: string;
  readonly lat: number;
  readonly lng: number;
  readonly category: MapPointCategory;
}

export interface McpToolCallDto {
  readonly toolName: string;
  readonly arguments: string;
  readonly resultSummary: string;
}

export interface DealerTicketDto {
  readonly ticketId: string;
  readonly vinModel: string;
  readonly rootCauseCategory: string;
  readonly technicalPayload: string;
}

export interface AiAnalysisResponse {
  readonly isFallback: boolean;
  readonly summary: string;
  readonly riskOrEfficiencyLevel: RiskOrEfficiencyLevel;
  readonly recommendedActions: readonly AiActionItem[];
  readonly mapPoints: readonly MapPointDto[];
  readonly mcpToolsExecuted: readonly McpToolCallDto[];
  readonly generatedTicket?: DealerTicketDto | null;
}

export interface HealthStatusResponse {
  readonly status: string;
  readonly service: string;
  readonly checks: {
    readonly datasets: string;
  };
  readonly timestamp: string;
}

export interface CodedRefusal {
  readonly status: number;
  readonly code: string;
  readonly errors?: Record<string, readonly string[]>;
}
