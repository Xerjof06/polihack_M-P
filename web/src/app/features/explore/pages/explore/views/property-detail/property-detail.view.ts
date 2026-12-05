import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import type { CoreModels } from '@Core/models';
import { CnButtonComponent } from '@Ui/index';

@Component({
  selector: 'cn-property-detail-view',
  imports: [CnButtonComponent],
  templateUrl: './property-detail.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnPropertyDetail',
  },
})
export class CnPropertyDetailView {
  public readonly analysis = input.required<CoreModels.PropertyAnalysis>();
  public readonly isFavorite = input.required<boolean>();
  public readonly redFlagHighlighted = input<boolean>(false);

  public readonly backToGrid = output<void>();
  public readonly toggleFavorite = output<string>();
  public readonly requestViewing = output<string>();

  protected formatPrice(price: number): string {
    return formatEurAmount(price);
  }

  protected heatingText(heating: CoreModels.HeatingType): string {
    switch (heating) {
      case 'central_own':
        return 'Centrală termică proprie';
      case 'district':
        return 'Termoficare centralizată';
      case 'electric':
        return 'Încălzire electrică';
    }
  }
}
