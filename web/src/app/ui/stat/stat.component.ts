import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { StatStatus } from '../ui.types';

@Component({
  selector: 'cn-stat',
  templateUrl: './stat.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnStat',
    '[class.cnStat--warn]': "status() === 'warn'",
    '[class.cnStat--crit]': "status() === 'crit'",
  },
})
export class CnStatComponent {
  public readonly label = input<string>('Metric');
  public readonly value = input<string>('--');
  public readonly subtext = input<string>('');
  public readonly badge = input<string>('LIVE');
  public readonly status = input<StatStatus>('ok');
}
