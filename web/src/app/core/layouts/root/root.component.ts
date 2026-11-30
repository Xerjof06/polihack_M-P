import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { BmwLoadingService } from '@Core/services/loading.service';
import { BmwAnnouncerComponent, BmwSkiplinkComponent, BmwTopProgressComponent } from '@Ui/index';

@Component({
  selector: 'bmw-root',
  imports: [RouterOutlet, BmwAnnouncerComponent, BmwSkiplinkComponent, BmwTopProgressComponent],
  templateUrl: './root.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwShell',
  },
})
export class BmwRootComponent {
  private readonly _loading = inject(BmwLoadingService);

  protected readonly isLoading = this._loading.isGlobalLoading;
}
