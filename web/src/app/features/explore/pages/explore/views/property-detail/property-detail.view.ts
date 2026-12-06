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
  public readonly isRequested = input<boolean>(false);

  public readonly backToGrid = output<void>();
  public readonly toggleFavorite = output<string>();
  public readonly requestViewing = output<CoreModels.Property>();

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

  protected isHouse(property: CoreModels.Property): boolean {
    return (
      property.vibeTags.some(tag => tag.toLowerCase() === 'house') ||
      property.title.toLowerCase().includes('casă')
    );
  }

  protected propertyTypeText(property: CoreModels.Property): string {
    if (this.isHouse(property)) {
      return 'Casă';
    }

    return property.rooms === 1 ? 'Garsonieră' : 'Apartament';
  }

  protected roomsText(rooms: number): string {
    return rooms === 1 ? '1 cameră' : `${rooms} camere`;
  }

  protected floorText(property: CoreModels.Property): string {
    if (this.isHouse(property)) {
      return property.totalFloors > 1 ? `P + ${property.totalFloors - 1}` : 'Parter';
    }

    return `${formatFloorLabel(property.floor)} / ${property.totalFloors}`;
  }

  protected heatingText(heating: CoreModels.HeatingType): string {
    switch (heating) {
      case 'central_own':
        return 'Centrală proprie';
      case 'district':
        return 'Termoficare';
      case 'electric':
        return 'Încălzire electrică';
    }
  }

  protected bathroomWindowText(property: CoreModels.Property): string {
    return property.description.toLowerCase().includes('fără geam')
      ? 'Nu (ventilație mecanică)'
      : 'Da';
  }
}
