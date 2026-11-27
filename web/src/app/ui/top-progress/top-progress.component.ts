import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  effect,
  input,
  untracked,
  viewChild,
} from '@angular/core';
import { BmwAnnouncerComponent } from '../announcer/announcer.component';

@Component({
  selector: 'bmw-top-progress',
  imports: [BmwAnnouncerComponent],
  templateUrl: './top-progress.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwTopProgress',
  },
})
export class BmwTopProgressComponent {
  private readonly _announcer = viewChild(BmwAnnouncerComponent);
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
