import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

@Component({
  selector: 'cn-card',
  templateUrl: './card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnCard',
    '[class.cnCard--raised]': 'raised()',
  },
})
export class CnCardComponent {
  public readonly raised = input<boolean, unknown>(false, { transform: booleanAttribute });
}
