import { DOCUMENT } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  booleanAttribute,
  inject,
  input,
  signal,
} from '@angular/core';

@Component({
  selector: 'bmw-skiplink',
  templateUrl: './skiplink.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwSkiplink',
    '[class.bmwSkiplink--visible]': 'visible()',
    '[class.is-focused]': 'focused()',
  },
})
export class BmwSkiplinkComponent {
  private readonly _document = inject(DOCUMENT);

  public readonly target = input<string>('#main');
  public readonly label = input<string>('Sari la conținut');
  public readonly visible = input<boolean, unknown>(false, { transform: booleanAttribute });

  protected readonly focused = signal(false);

  protected skip(event: Event): void {
    event.preventDefault();

    const target = this.find(this.target());

    if (!target) {
      return;
    }

    if (!target.hasAttribute('tabindex')) {
      target.setAttribute('tabindex', '-1');
    }

    target.focus();

    if (typeof target.scrollIntoView === 'function') {
      target.scrollIntoView({ block: 'start' });
    }
  }

  private find(selector: string): HTMLElement | null {
    try {
      return this._document.querySelector<HTMLElement>(selector);
    } catch {
      return null;
    }
  }
}
