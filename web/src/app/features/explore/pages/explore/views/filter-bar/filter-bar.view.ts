import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import type { CoreModels } from '@Core/models';
import { CnButtonComponent } from '@Ui/index';

@Component({
  selector: 'cn-filter-bar-view',
  imports: [CnButtonComponent],
  templateUrl: './filter-bar.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnFilterBar',
  },
})
export class CnFilterBarView {
  public readonly mode = input.required<CoreModels.ListingMode>();
  public readonly filters = input.required<CoreModels.PropertyFilters>();
  public readonly neighborhoods = input.required<readonly CoreModels.Neighborhood[]>();
  public readonly favoriteCount = input.required<number>();
  public readonly comparisonCount = input.required<number>();
  public readonly favoritesOnly = input.required<boolean>();
  public readonly assistantOpen = input.required<boolean>();
  public readonly scheduledCount = input.required<number>();

  public readonly modeChange = output<CoreModels.ListingMode>();
  public readonly filtersChange = output<Partial<CoreModels.PropertyFilters>>();
  public readonly favoritesOnlyToggle = output<void>();
  public readonly openCompare = output<void>();
  public readonly toggleAssistant = output<void>();

  protected readonly budgetMaxLimit = computed(() => (this.mode() === 'rent' ? 1400 : 320000));
  protected readonly budgetMinLimit = computed(() => (this.mode() === 'rent' ? 350 : 90000));
  protected readonly budgetStep = computed(() => (this.mode() === 'rent' ? 20 : 5000));
  protected readonly activeBudget = computed(
    () => this.filters().maxPrice ?? this.budgetMaxLimit(),
  );

  protected onBudgetInput(event: Event): void {
    const target = event.target;

    if (target instanceof HTMLInputElement) {
      const value = Number(target.value);

      if (Number.isFinite(value)) {
        this.filtersChange.emit({ maxPrice: value });
      }
    }
  }

  protected onNeighborhoodChange(event: Event): void {
    const target = event.target;

    if (target instanceof HTMLSelectElement) {
      this.filtersChange.emit({ neighborhoodId: target.value === '' ? null : target.value });
    }
  }

  protected toggleRooms(rooms: number): void {
    const current = this.filters().rooms;
    this.filtersChange.emit({ rooms: current === rooms ? null : rooms });
  }

  protected toggleCozyVibe(): void {
    const current = this.filters().vibeTags;
    const hasCozy = current.includes('cozy');
    this.filtersChange.emit({
      vibeTags: hasCozy ? current.filter(tag => tag !== 'cozy') : [...current, 'cozy'],
    });
  }

  protected hasCozyVibe(): boolean {
    return this.filters().vibeTags.includes('cozy');
  }
}
