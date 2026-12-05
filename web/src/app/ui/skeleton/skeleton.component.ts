import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SkeletonKind } from '../ui.types';

@Component({
  selector: 'cn-skeleton',
  templateUrl: './skeleton.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnSkeleton',
    'aria-hidden': 'true',
    '[class.cnSkeleton--block]': "kind() === 'block'",
    '[style.width]': 'width()',
  },
})
export class CnSkeletonComponent {
  public readonly kind = input<SkeletonKind>('line');
  public readonly width = input<string | null>(null);
}
