import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import type { CoreModels } from '@Core/models';
import { SharedConstants } from '@Shared/constants';
import { BmwButtonComponent } from '@Ui/index';

@Component({
  selector: 'bmw-diagnosis-panel',
  imports: [BmwButtonComponent],
  templateUrl: './diagnosis-panel.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwDiagnosis',
  },
})
export class BmwDiagnosisPanelView {
  private readonly _destroyRef = inject(DestroyRef);

  public readonly data = input.required<CoreModels.AiAnalysisResponse>();

  protected readonly copied = signal(false);
  protected readonly visibleMcpTools = signal<readonly CoreModels.McpToolCallDto[]>([]);
  protected readonly isTracingMcp = signal(false);

  private _stepTimers: ReturnType<typeof setTimeout>[] = [];
  private _copyTimer: ReturnType<typeof setTimeout> | undefined;

  public constructor() {
    effect(() => {
      const response = this.data();
      this.startSequentialMcpTrace(response.mcpToolsExecuted);
    });

    this._destroyRef.onDestroy(() => {
      this.clearStepTimers();

      if (this._copyTimer !== undefined) {
        clearTimeout(this._copyTimer);
      }
    });
  }

  protected copyDealerTicket(ticket: CoreModels.DealerTicketDto): void {
    const formattedReport = [
      '=== BMW CONNECTED SERVICES DOCTOR - SMART DEALER TICKET ===',
      `Ticket ID: ${ticket.ticketId}`,
      `Vehicul / VIN: ${ticket.vinModel}`,
      `Categorie Cauza: ${ticket.rootCauseCategory}`,
      `Payload Tehnic CarData: ${ticket.technicalPayload}`,
      `Rezumat Diagnoza: ${this.data().summary}`,
    ].join('\n');

    if (typeof navigator !== 'undefined' && navigator.clipboard) {
      void navigator.clipboard.writeText(formattedReport).catch(() => undefined);
    }

    if (this._copyTimer !== undefined) {
      clearTimeout(this._copyTimer);
    }

    this.copied.set(true);
    this._copyTimer = setTimeout(() => this.copied.set(false), SharedConstants.TOAST_DURATION_MS);
  }

  private startSequentialMcpTrace(tools: readonly CoreModels.McpToolCallDto[]): void {
    this.clearStepTimers();
    this.visibleMcpTools.set([]);

    if (tools.length === 0) {
      this.isTracingMcp.set(false);

      return;
    }

    this.isTracingMcp.set(true);

    tools.forEach((tool, idx) => {
      const timer = setTimeout(() => {
        this.visibleMcpTools.update(prev => [...prev, tool]);

        if (idx === tools.length - 1) {
          this.isTracingMcp.set(false);
        }
      }, idx * SharedConstants.MCP_TRACE_STEP_DELAY_MS);

      this._stepTimers.push(timer);
    });
  }

  private clearStepTimers(): void {
    this._stepTimers.forEach(timer => clearTimeout(timer));
    this._stepTimers = [];
  }
}
