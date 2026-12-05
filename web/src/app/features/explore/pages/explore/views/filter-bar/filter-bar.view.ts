import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  input,
  output,
  signal,
} from '@angular/core';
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
  public readonly mode = input.required<CoreModels.ListingFilterMode>();
  public readonly filters = input.required<CoreModels.PropertyFilters>();
  public readonly totalCount = input.required<number>();
  public readonly loading = input<boolean>(false);
  public readonly favoritesOnly = input<boolean>(false);
  public readonly favoriteCount = input<number>(0);

  public readonly modeChange = output<CoreModels.ListingFilterMode>();
  public readonly filtersChange = output<Partial<CoreModels.PropertyFilters>>();
  public readonly resetFilters = output<void>();
  public readonly favoritesOnlyToggle = output<void>();

  protected readonly searchDraft = signal<string>('');
  private readonly _appliedSearchQuery = computed(() => this.filters().searchQuery ?? '');

  protected readonly headingText = computed(() => {
    const count = this.totalCount();

    if (this.favoritesOnly()) {
      return `Favorite (${count})`;
    }

    switch (this.mode()) {
      case 'buy':
        return `Apartamente de cumpărat (${count})`;
      case 'rent':
        return `Apartamente de închiriat (${count})`;
      case 'all':
        return `Toate apartamentele (${count})`;
    }
  });

  protected readonly roomsValue = computed(() => {
    const rooms = this.filters().rooms;

    return rooms === null ? '' : String(rooms);
  });

  protected readonly hasActiveFilters = computed(() => {
    const current = this.filters();

    return (
      this.mode() !== 'all' ||
      this.searchDraft().trim().length > 0 ||
      (current.searchQuery !== null && current.searchQuery.trim().length > 0) ||
      current.rooms !== null ||
      this.favoritesOnly() ||
      current.neighborhoodId !== null ||
      current.vibeTags.length > 0 ||
      current.petFriendly ||
      current.centralHeatingOnly ||
      current.workFromHomeReady ||
      current.maxPrice !== null ||
      current.minSqm !== null
    );
  });

  public constructor() {
    effect(() => {
      this.searchDraft.set(this._appliedSearchQuery());
    });
  }

  protected onModeSelect(nextMode: CoreModels.ListingFilterMode): void {
    if (nextMode !== this.mode() || this.favoritesOnly()) {
      this.modeChange.emit(nextMode);
    }
  }

  protected onToggleFavorites(): void {
    this.favoritesOnlyToggle.emit();
  }

  protected onSearchInput(event: Event): void {
    const target = event.target;

    if (target instanceof HTMLInputElement) {
      this.searchDraft.set(target.value);
    }
  }

  protected onRoomsChange(event: Event): void {
    const target = event.target;

    if (target instanceof HTMLSelectElement) {
      if (target.value === '') {
        this.filtersChange.emit({ rooms: null });

        return;
      }

      const parsed = Number(target.value);

      if (Number.isFinite(parsed) && parsed > 0) {
        this.filtersChange.emit({ rooms: parsed });
      }
    }
  }

  protected onSubmit(event: Event): void {
    event.preventDefault();

    if (this.loading()) {
      return;
    }

    const trimmed = this.searchDraft().trim();
    this.filtersChange.emit({ searchQuery: trimmed.length > 0 ? trimmed : null });
  }

  protected onReset(): void {
    this.searchDraft.set('');
    this.resetFilters.emit();
  }
}
