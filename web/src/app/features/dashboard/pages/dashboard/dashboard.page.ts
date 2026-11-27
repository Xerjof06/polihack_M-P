import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, Subject, of } from 'rxjs';
import { catchError, finalize, map, switchMap, tap } from 'rxjs/operators';
import { DashboardConstants } from '@App/features/dashboard/constants';
import { adaptMockForScenario } from '@App/features/dashboard/helpers/mock-response.helper';
import type { DashboardModels } from '@App/features/dashboard/models';
import { BmwDiagnosisPanelView } from '@App/features/dashboard/pages/dashboard/views/diagnosis-panel/diagnosis-panel.view';
import { BmwScenarioControlsView } from '@App/features/dashboard/pages/dashboard/views/scenario-controls/scenario-controls.view';
import { BmwDiagnosticsApiService } from '@App/features/dashboard/services/diagnostics-api.service';
import type { CoreModels } from '@Core/models';
import { BmwDataModeService } from '@Core/services/data-mode.service';
import { BmwErrorHandlerService } from '@Core/services/error-handler.service';
import { BmwNoticeComponent, BmwSkeletonComponent, BmwStatComponent, NoticeKind } from '@Ui/index';

interface DashboardNotice {
  readonly kind: NoticeKind;
  readonly text: string;
}

@Component({
  selector: 'bmw-dashboard-page',
  imports: [
    BmwStatComponent,
    BmwNoticeComponent,
    BmwSkeletonComponent,
    BmwScenarioControlsView,
    BmwDiagnosisPanelView,
  ],
  templateUrl: './dashboard.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwDashboard',
  },
})
export class BmwDashboardPage implements OnInit {
  private readonly _diagnosticsApi = inject(BmwDiagnosticsApiService);
  private readonly _dataMode = inject(BmwDataModeService);
  private readonly _errorHandler = inject(BmwErrorHandlerService);
  private readonly _analyzeTrigger$ = new Subject<CoreModels.AiAnalysisRequest>();

  protected readonly predefinedScenarios = DashboardConstants.PREDEFINED_SCENARIOS;
  protected readonly state = {
    activeScenario: signal<DashboardModels.PredefinedScenario>(this.predefinedScenarios[0]),
    selectedScenarioLabel: signal<string>(this.predefinedScenarios[0].label),
    symptomInput: signal<string>(this.predefinedScenarios[0].symptomInput),
    loading: signal<boolean>(false),
    analysis: signal<CoreModels.AiAnalysisResponse | null>(null),
    notice: signal<DashboardNotice | null>(null),
  };

  public constructor() {
    this.listenToAnalysisRequests();
  }

  public ngOnInit(): void {
    this.triggerAnalysis(this.state.symptomInput());
  }

  protected onScenarioChange(scenarioLabel: string): void {
    const found =
      this.predefinedScenarios.find(item => item.label === scenarioLabel) ??
      this.predefinedScenarios[0];

    this.state.activeScenario.set(found);
    this.state.selectedScenarioLabel.set(found.label);
    this.state.symptomInput.set(found.symptomInput);
    this.triggerAnalysis(found.symptomInput);
  }

  protected onAnalyzeSubmit(submission: DashboardModels.AnalyzeFormSubmit): void {
    this.state.selectedScenarioLabel.set(submission.scenarioLabel);
    this.state.symptomInput.set(submission.symptomInput);
    this.triggerAnalysis(submission.symptomInput);
  }

  private triggerAnalysis(symptom: string): void {
    this._analyzeTrigger$.next({
      vehicleId: this.state.activeScenario().vehicleId,
      symptomInput: symptom,
      scenarioName: this.state.selectedScenarioLabel(),
    });
  }

  private listenToAnalysisRequests(): void {
    this._analyzeTrigger$
      .pipe(
        tap(() => {
          this.state.loading.set(true);
          this.state.notice.set(null);
          this._dataMode.setGlobalLoading(true);
        }),
        switchMap(request => this.executeAnalysis(request)),
        takeUntilDestroyed(),
      )
      .subscribe();
  }

  private executeAnalysis(
    request: CoreModels.AiAnalysisRequest,
  ): Observable<CoreModels.AiAnalysisResponse | null> {
    const stream$ = this._dataMode.useMockMode()
      ? this._diagnosticsApi
          .loadSampleMock()
          .pipe(map(defaultMock => adaptMockForScenario(defaultMock, request)))
      : this._diagnosticsApi
          .analyzeScenario(request)
          .pipe(catchError((error: unknown) => this.handleLiveFailure(error, request)));

    return stream$.pipe(
      tap(response => {
        if (response !== null) {
          this.state.analysis.set(response);
        }
      }),
      finalize(() => {
        this.state.loading.set(false);
        this._dataMode.setGlobalLoading(false);
      }),
    );
  }

  private handleLiveFailure(
    error: unknown,
    request: CoreModels.AiAnalysisRequest,
  ): Observable<CoreModels.AiAnalysisResponse | null> {
    const message = this._errorHandler.handleError(error);

    if (error instanceof HttpErrorResponse && error.status >= 400 && error.status < 500) {
      this.state.notice.set({ kind: 'danger', text: message });

      return of(null);
    }

    this.state.notice.set({
      kind: 'warning',
      text: `${message} S-a comutat automat pe răspunsul Mock local.`,
    });

    return this._diagnosticsApi.loadSampleMock().pipe(
      map(defaultMock => adaptMockForScenario(defaultMock, request)),
      catchError(() => of(null)),
    );
  }
}
