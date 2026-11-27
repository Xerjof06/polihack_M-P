import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { BmwDataModeService } from '@Core/services/data-mode.service';
import {
  BmwAnnouncerComponent,
  BmwButtonComponent,
  BmwSkiplinkComponent,
  BmwStatusComponent,
  BmwTopProgressComponent,
} from '@Ui/index';

@Component({
  selector: 'bmw-root',
  imports: [
    RouterOutlet,
    BmwAnnouncerComponent,
    BmwButtonComponent,
    BmwSkiplinkComponent,
    BmwStatusComponent,
    BmwTopProgressComponent,
  ],
  templateUrl: './root.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwShell',
  },
})
export class BmwRootComponent {
  private readonly _dataMode = inject(BmwDataModeService);

  protected readonly useMockMode = this._dataMode.useMockMode;
  protected readonly modeLabel = this._dataMode.modeLabel;
  protected readonly isLoading = this._dataMode.isGlobalLoading;
  protected readonly correlationId = this._dataMode.lastCorrelationId;

  protected toggleMode(): void {
    this._dataMode.toggleMode();
  }
}
