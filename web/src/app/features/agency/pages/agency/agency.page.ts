import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { of } from 'rxjs';
import { catchError, finalize } from 'rxjs/operators';
import {
  CnLeadCardView,
  LeadStatusChangeEvent,
} from '@App/features/agency/pages/agency/views/lead-card/lead-card.view';
import type { CoreModels } from '@Core/models';
import { CnErrorHandlerService } from '@Core/services/error-handler.service';
import { CnLeadsApiService } from '@Core/services/leads-api.service';
import { CnNoticeComponent, CnSkeletonComponent } from '@Ui/index';

export type AgencyStatusFilter = 'all' | CoreModels.LeadStatus;

interface StatusFilterTab {
  readonly id: AgencyStatusFilter;
  readonly label: string;
}

const STATUS_TABS: readonly StatusFilterTab[] = [
  { id: 'all', label: 'Toate' },
  { id: 'new', label: 'Noi' },
  { id: 'contacted', label: 'Contactate' },
  { id: 'scheduled', label: 'Programate' },
  { id: 'archived', label: 'Arhivate' },
];

@Component({
  selector: 'cn-agency-page',
  imports: [CnLeadCardView, CnNoticeComponent, CnSkeletonComponent],
  templateUrl: './agency.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnAgency',
  },
})
export class CnAgencyPage implements OnInit {
  private readonly _leadsApi = inject(CnLeadsApiService);
  private readonly _errorHandler = inject(CnErrorHandlerService);
  private readonly _destroyRef = inject(DestroyRef);

  protected readonly statusTabs = STATUS_TABS;
  protected readonly skeletonSlots: readonly number[] = [1, 2, 3];

  protected readonly leads = signal<readonly CoreModels.PreQualifiedLead[]>([]);
  protected readonly activeFilter = signal<AgencyStatusFilter>('all');
  protected readonly loading = signal<boolean>(true);
  protected readonly updatingLeadId = signal<string | null>(null);
  protected readonly noticeText = signal<string | null>(null);

  protected readonly filteredLeads = computed(() => {
    const filter = this.activeFilter();
    const items = this.leads();

    return filter === 'all' ? items : items.filter(item => item.status === filter);
  });

  public ngOnInit(): void {
    this.loadLeads();
  }

  protected countForTab(tab: AgencyStatusFilter): number {
    const items = this.leads();

    return tab === 'all' ? items.length : items.filter(item => item.status === tab).length;
  }

  protected onStatusChange(event: LeadStatusChangeEvent): void {
    this.updatingLeadId.set(event.id);
    this.noticeText.set(null);

    this._leadsApi
      .updateLeadStatus(event.id, event.status)
      .pipe(
        catchError((error: unknown) => {
          this.noticeText.set(this._errorHandler.handleError(error));

          return of(null);
        }),
        finalize(() => this.updatingLeadId.set(null)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(updated => {
        if (updated !== null) {
          this.leads.update(items => items.map(item => (item.id === updated.id ? updated : item)));
        }
      });
  }

  private loadLeads(): void {
    this.loading.set(true);
    this.noticeText.set(null);

    this._leadsApi
      .getLeads('all')
      .pipe(
        catchError((error: unknown) => {
          this.noticeText.set(this._errorHandler.handleError(error));

          return of([]);
        }),
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this._destroyRef),
      )
      .subscribe(items => this.leads.set(items));
  }
}
