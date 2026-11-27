import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  Renderer2,
  booleanAttribute,
  computed,
  inject,
  input,
  viewChild,
} from '@angular/core';
import { ButtonSize, ButtonType, ButtonVariant } from '../ui.types';

@Component({
  selector: 'bmw-button',
  templateUrl: './button.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwButton',
    '[class.bmwButton--primary]': "variant() === 'primary'",
    '[class.bmwButton--secondary]': "variant() === 'secondary'",
    '[class.bmwButton--success]': "variant() === 'success'",
    '[class.bmwButton--sm]': "size() === 'sm'",
    '[class.bmwButton--block]': 'block()',
    '[class.is-loading]': 'loading()',
    '[class.is-disabled]': 'disabled()',
  },
})
export class BmwButtonComponent {
  private readonly _control = viewChild.required<ElementRef<HTMLButtonElement>>('control');

  public readonly label = input<string>('');
  public readonly variant = input<ButtonVariant>('secondary');
  public readonly size = input<ButtonSize | null>(null);
  public readonly block = input<boolean, unknown>(false, { transform: booleanAttribute });
  public readonly type = input<ButtonType>('button');
  public readonly loading = input<boolean, unknown>(false, { transform: booleanAttribute });
  public readonly loadingLabel = input<string>('');
  public readonly disabled = input<boolean, unknown>(false, { transform: booleanAttribute });

  protected readonly inactive = computed(() => this.disabled() || this.loading());
  protected readonly text = computed(() =>
    this.loading() ? this.loadingLabel() || this.label() : this.label(),
  );

  public constructor() {
    const host = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
    const unlisten = inject(Renderer2).listen(
      host,
      'click',
      (event: Event) => {
        if (this.inactive()) {
          event.preventDefault();
          event.stopImmediatePropagation();
        }
      },
      { capture: true },
    );
    inject(DestroyRef).onDestroy(unlisten);
  }

  public focus(): void {
    this._control().nativeElement.focus();
  }
}
