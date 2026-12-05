import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterOutlet } from '@angular/router';
import { CnHealthApiService } from '@Core/services/health-api.service';
import { CnLoadingService } from '@Core/services/loading.service';
import {
  CnAnnouncerComponent,
  CnSkiplinkComponent,
  CnStatusComponent,
  CnTopProgressComponent,
  StatusKind,
} from '@Ui/index';

@Component({
  selector: 'cn-root',
  imports: [
    RouterOutlet,
    CnAnnouncerComponent,
    CnSkiplinkComponent,
    CnStatusComponent,
    CnTopProgressComponent,
  ],
  templateUrl: './root.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnShell',
  },
})
export class CnRootComponent implements OnInit {
  private readonly _loading = inject(CnLoadingService);
  private readonly _healthApi = inject(CnHealthApiService);
  private readonly _healthSubscription = this._healthApi.checkHealth().pipe(takeUntilDestroyed());

  protected readonly isLoading = this._loading.isGlobalLoading;
  protected readonly healthKind = signal<StatusKind>('neutral');
  protected readonly healthLabel = signal<string>('Conectare PostgreSQL...');

  public ngOnInit(): void {
    this._healthSubscription.subscribe({
      next: health => {
        const ok = health.status === 'Healthy';
        this.healthKind.set(ok ? 'success' : 'warning');
        this.healthLabel.set(ok ? 'PostgreSQL activ' : 'Verificare bază de date');
      },
      error: () => {
        this.healthKind.set('danger');
        this.healthLabel.set('Backend offline');
      },
    });
  }
}
