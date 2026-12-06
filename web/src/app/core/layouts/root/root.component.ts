import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { CnLoadingService } from '@Core/services/loading.service';
import { CnAnnouncerComponent, CnSkiplinkComponent, CnTopProgressComponent } from '@Ui/index';

@Component({
  selector: 'cn-root',
  imports: [
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    CnAnnouncerComponent,
    CnSkiplinkComponent,
    CnTopProgressComponent,
  ],
  templateUrl: './root.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnShell',
  },
})
export class CnRootComponent {
  private readonly _loading = inject(CnLoadingService);

  protected readonly isLoading = this._loading.isGlobalLoading;
}
