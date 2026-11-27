import type { StatStatus } from '@Ui/index';

export interface PredefinedScenario {
  readonly id: string;
  readonly label: string;
  readonly vehicleId: string;
  readonly symptomInput: string;
  readonly vehicleOsKpi: string;
  readonly vehicleOsSubtext: string;
  readonly syncKpi: string;
  readonly syncSubtext: string;
  readonly syncStatus: StatStatus;
  readonly syncBadge: string;
  readonly privacyKpi: string;
  readonly privacySubtext: string;
  readonly privacyStatus: StatStatus;
  readonly privacyBadge: string;
}

export interface AnalyzeFormSubmit {
  readonly scenarioLabel: string;
  readonly symptomInput: string;
}
