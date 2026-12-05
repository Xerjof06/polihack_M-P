import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  effect,
  input,
  untracked,
  viewChild,
} from '@angular/core';
import { CnAnnouncerComponent } from '../announcer/announcer.component';

@Component({
  selector: 'cn-top-progress',
  imports: [CnAnnouncerComponent],
  templateUrl: './top-progress.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnTopProgress',
  },
})
export class CnTopProgressComponent {
  private readonly _announcer = viewChild(CnAnnouncerComponent);
  private _announced = false;

  public readonly active = input<boolean, unknown>(false, { transform: booleanAttribute });
  public readonly label = input<string>('Se încarcă');

  public constructor() {
    effect(() => {
      const announcer = this._announcer();
      const active = this.active();

      if (!announcer) {
        return;
      }

      if (!active) {
        this._announced = false;

        return;
      }

      if (!this._announced) {
        this._announced = true;
        const text = untracked(() => this.label());
        void announcer.announce(text);
      }
    });
  }
}
