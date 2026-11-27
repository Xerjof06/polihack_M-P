import { LiveAnnouncer } from '@angular/cdk/a11y';
import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  booleanAttribute,
  inject,
  input,
  output,
} from '@angular/core';

@Component({
  selector: 'bmw-announcer',
  templateUrl: './announcer.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwAnnouncer',
  },
})
export class BmwAnnouncerComponent implements OnInit {
  private readonly _liveAnnouncer = inject(LiveAnnouncer);
  private readonly _document = inject(DOCUMENT);
  private readonly _destroyRef = inject(DestroyRef);

  public readonly pageTitle = input<boolean, unknown>(false, { transform: booleanAttribute });
  public readonly announced = output<string>();

  public ngOnInit(): void {
    if (this.pageTitle()) {
      void this.announce(this._document.title);
    }
  }

  public async announce(text: string): Promise<void> {
    await this._liveAnnouncer.announce(text, 'polite');

    if (this._destroyRef.destroyed) {
      return;
    }

    this.announced.emit(text);
  }
}
