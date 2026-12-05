import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import type { CoreModels } from '@Core/models';
import { CnButtonComponent } from '@Ui/index';

@Component({
  selector: 'cn-property-compare-view',
  imports: [CnButtonComponent],
  templateUrl: './property-compare.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnCompare',
  },
})
export class CnPropertyCompareView {
  public readonly comparison = input.required<CoreModels.PropertyComparison>();

  public readonly backToGrid = output<void>();
  public readonly selectProperty = output<string>();

  protected formatPrice(price: number): string {
    return formatEurAmount(price);
  }
}
