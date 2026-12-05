import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  input,
  output,
  viewChild,
} from '@angular/core';
import { formatFloorLabel } from '@App/features/explore/helpers/property-display.helper';
import { CnBasePropertyView } from '@App/features/explore/pages/explore/views/base-property.view';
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
export class CnPropertyDetailView extends CnBasePropertyView {
  public readonly analysis = input.required<CoreModels.PropertyAnalysis>();
  public readonly isFavorite = input.required<boolean>();
  public readonly redFlagHighlighted = input<boolean>(false);

  public readonly backToGrid = output<void>();
  public readonly toggleFavorite = output<string>();
  public readonly requestViewing = output<string>();

  private readonly _detailHeading = viewChild<ElementRef<HTMLHeadingElement>>('detailHeading');

  public constructor() {
    super();

    effect(() => {
      const propertyId = this.analysis().property.id;
      const heading = this._detailHeading()?.nativeElement;

      if (propertyId.length > 0 && heading !== undefined) {
        heading.focus();
      }
    });
  }

  protected floorText(property: CoreModels.Property): string {
    return `${formatFloorLabel(property.floor)} / ${property.totalFloors}`;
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
