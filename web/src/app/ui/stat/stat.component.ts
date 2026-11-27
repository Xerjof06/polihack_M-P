import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { StatStatus } from '../ui.types';

@Component({
  selector: 'bmw-stat',
  templateUrl: './stat.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwStat',
    '[class.bmwStat--warn]': "status() === 'warn'",
    '[class.bmwStat--crit]': "status() === 'crit'",
  },
})
export class BmwStatComponent {
  public readonly label = input<string>('Metric');
  public readonly value = input<string>('--');
  public readonly subtext = input<string>('');
  public readonly badge = input<string>('LIVE');
  public readonly status = input<StatStatus>('ok');
}
