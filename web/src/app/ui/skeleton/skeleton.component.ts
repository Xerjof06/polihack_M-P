import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { SkeletonKind } from '../ui.types';

@Component({
  selector: 'bmw-skeleton',
  templateUrl: './skeleton.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'bmwSkeleton',
    'aria-hidden': 'true',
    '[class.bmwSkeleton--block]': "kind() === 'block'",
    '[style.width]': 'width()',
  },
})
export class BmwSkeletonComponent {
  public readonly kind = input<SkeletonKind>('line');
  public readonly width = input<string | null>(null);
}
