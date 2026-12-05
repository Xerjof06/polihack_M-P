import { Directive, ElementRef, Injector, afterNextRender, inject } from '@angular/core';

@Directive({
  selector: 'form[cnFocusFirstInvalid]',
  host: {
    '(ngSubmit)': 'onNgSubmit()',
  },
})
export class CnFocusFirstInvalidDirective {
  private readonly _host = inject<ElementRef<HTMLFormElement>>(ElementRef);
  private readonly _injector = inject(Injector);

  public onNgSubmit(): void {
    afterNextRender(
      () => {
        const target = this._host.nativeElement.querySelector<HTMLElement>(
          ':scope input.ng-invalid, :scope select.ng-invalid, :scope textarea.ng-invalid',
        );

        target?.focus();
      },
      { injector: this._injector },
    );
  }
}
