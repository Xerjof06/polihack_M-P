import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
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
export class CnPropertyGridView {
  public readonly properties = input.required<readonly CoreModels.Property[]>();
  public readonly favoriteIds = input.required<readonly string[]>();
  public readonly comparisonIds = input.required<readonly string[]>();
  public readonly highlightedId = input<string | null>(null);
  public readonly loading = input<boolean>(false);

  public readonly selectProperty = output<string>();
  public readonly toggleFavorite = output<string>();
  public readonly toggleCompare = output<string>();
  public readonly dismissProperty = output<string>();
  public readonly resetFilters = output<void>();

  protected isFavorite(id: string): boolean {
    return this.favoriteIds().includes(id);
  }

  protected isCompared(id: string): boolean {
    return this.comparisonIds().includes(id);
  }

  protected verdictLabel(verdict: CoreModels.FairPriceVerdict): string {
    switch (verdict) {
      case 'great_deal':
        return 'Ofertă excelentă';
      case 'fair':
        return 'Preț corect';
      case 'slightly_overpriced':
        return 'Ușor negociabil';
      case 'overpriced':
        return 'Peste piață';
      case 'suspicious_red_flags':
        return 'Semnale de risc';
    }
  }

  protected heatingLabel(heating: CoreModels.HeatingType): string {
    switch (heating) {
      case 'central_own':
        return 'Centrală proprie';
      case 'district':
        return 'Termoficare';
      case 'electric':
        return 'Încălzire electrică';
    }
  }
}
