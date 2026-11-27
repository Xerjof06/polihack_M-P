import { ChangeDetectionStrategy, Component, booleanAttribute, input } from '@angular/core';

@Component({
  selector: 'bmw-card',
  templateUrl: './card.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwCard',
    '[class.bmwCard--raised]': 'raised()',
  },
})
export class BmwCardComponent {
  public readonly raised = input<boolean, unknown>(false, { transform: booleanAttribute });
}
