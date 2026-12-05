import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { formatPropertyMetadata } from '@App/features/explore/helpers/property-display.helper';
import { CnBasePropertyView } from '@App/features/explore/pages/explore/views/base-property.view';
import type { CoreModels } from '@Core/models';
import { CnButtonComponent, CnSkeletonComponent } from '@Ui/index';

@Component({
  selector: 'cn-property-grid-view',
  imports: [CnButtonComponent, CnSkeletonComponent],
  templateUrl: './property-grid.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnPropertyGrid',
  },
})
export class CnPropertyGridView extends CnBasePropertyView {
  public readonly properties = input.required<readonly CoreModels.Property[]>();
  public readonly favoriteIds = input.required<readonly string[]>();
  public readonly comparisonIds = input.required<readonly string[]>();
  public readonly activeMode = input<CoreModels.ListingFilterMode>('all');
  public readonly highlightedId = input<string | null>(null);
  public readonly loading = input<boolean>(false);

  public readonly selectProperty = output<string>();
  public readonly toggleFavorite = output<string>();
  public readonly toggleCompare = output<string>();
  public readonly dismissProperty = output<string>();
  public readonly resetFilters = output<void>();

  protected readonly skeletonSlots: readonly number[] = [1, 2, 3];

  protected isFavorite(id: string): boolean {
    return this.favoriteIds().includes(id);
  }

  protected isCompared(id: string): boolean {
    return this.comparisonIds().includes(id);
  }

  protected metadataLine(item: CoreModels.Property): string {
    return formatPropertyMetadata(item);
  }

  protected onCardKeydown(event: KeyboardEvent, propertyId: string): void {
    if (event.target !== event.currentTarget) {
      return;
    }

    if (event.key === 'Enter' || event.key === ' ') {
      event.preventDefault();
      this.selectProperty.emit(propertyId);
    }
  }

  protected onToggleFavorite(event: Event, propertyId: string): void {
    event.stopPropagation();
    this.toggleFavorite.emit(propertyId);
  }

  protected onToggleCompare(event: Event, propertyId: string): void {
    event.stopPropagation();
    this.toggleCompare.emit(propertyId);
  }
}
