import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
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

  private _copyTimer: ReturnType<typeof setTimeout> | undefined;

  public constructor() {
    this._destroyRef.onDestroy(() => {
      if (this._copyTimer !== undefined) {
        clearTimeout(this._copyTimer);
      }
    });
  }

  protected riskLabel(level: CoreModels.RiskOrEfficiencyLevel): string {
    if (level === 'OPTIMAL') {
      return 'Optim';
    }

    if (level === 'CRITICAL') {
      return 'Critic';
    }

    return 'Atenție';
  }

  protected priorityLabel(priority: CoreModels.ActionPriority): string {
    if (priority === 'HIGH') {
      return 'Prioritar';
    }

    if (priority === 'LOW') {
      return 'Preventiv';
    }

    return 'Recomandat';
  }

  protected copyDealerTicket(ticket: CoreModels.DealerTicketDto): void {
    const formattedReport = [
      '=== BMW CONNECTED SERVICES DOCTOR - DEALER TICKET ===',
      `Ticket ID: ${ticket.ticketId}`,
      `Vehicul / VIN: ${ticket.vinModel}`,
      `Categorie Cauza: ${ticket.rootCauseCategory}`,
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
}
