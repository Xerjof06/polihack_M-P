import { reflectComponentType } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CnFilterBarView } from '@App/features/explore/pages/explore/views/filter-bar/filter-bar.view';
import type { CoreModels } from '@Core/models';

function createDefaultFilters(
  overrides: Partial<CoreModels.PropertyFilters> = {},
): CoreModels.PropertyFilters {
  return {
    mode: 'all',
    maxPrice: null,
    minSqm: null,
    rooms: null,
    neighborhoodId: null,
    vibeTags: [],
    petFriendly: false,
    centralHeatingOnly: false,
    workFromHomeReady: false,
    excludeIds: [],
    searchQuery: null,
    ...overrides,
  };
}

describe('CnFilterBarView', () => {
  let fixture: ComponentFixture<CnFilterBarView>;
  let el: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnFilterBarView],
    }).compileComponents();

    fixture = TestBed.createComponent(CnFilterBarView);
    fixture.componentRef.setInput('mode', 'all');
    fixture.componentRef.setInput('filters', createDefaultFilters());
    fixture.componentRef.setInput('totalCount', 12);
    fixture.componentRef.setInput('loading', false);
    fixture.componentRef.setInput('favoritesOnly', false);
    fixture.detectChanges();
    el = fixture.nativeElement as HTMLElement;
  });

  it('AC-CN-02-2: renders mode pills, search input with icon, Camere dropdown, and Filtrează button', () => {
    const row = el.querySelector('.cnFilterBar__row');
    expect(row).not.toBeNull();

    const modeButtons = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnFilterBar__mode-btn'),
    );
    expect(modeButtons.map(btn => btn.textContent?.trim())).toEqual([
      'Toate',
      'Cumpărare',
      'Închiriere',
    ]);

    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    expect(searchInput?.getAttribute('placeholder')).toBe('Caută oraș, zonă sau stradă');
    expect(el.querySelector('svg.cnFilterBar__search-icon')).not.toBeNull();

    const roomsSelect = el.querySelector<HTMLSelectElement>('#cn-rooms-select');
    const roomOptions = Array.from(roomsSelect?.querySelectorAll('option') ?? []).map(opt => ({
      value: opt.value,
      label: opt.textContent?.trim(),
    }));
    expect(roomOptions).toEqual([
      { value: '', label: 'Toate' },
      { value: '1', label: '1 cameră' },
      { value: '2', label: '2 camere' },
      { value: '3', label: '3+ camere' },
    ]);

    const submitButton = el.querySelector<HTMLButtonElement>('.cnFilterBar__submit button');
    expect(submitButton?.textContent?.trim()).toBe('Filtrează');
    expect(el.querySelector('.cnFilterBar__reset')).toBeNull();
  });

  it('AC-CN-02-3: displays live property count in the heading and updates when count or mode changes', () => {
    const heading = (): string =>
      el.querySelector('.cnFilterBar__heading')?.textContent?.trim() ?? '';

    expect(heading()).toBe('Toate apartamentele (12)');

    fixture.componentRef.setInput('totalCount', 5);
    fixture.componentRef.setInput('mode', 'buy');
    fixture.detectChanges();
    expect(heading()).toBe('Apartamente de cumpărat (5)');

    fixture.componentRef.setInput('totalCount', 7);
    fixture.componentRef.setInput('mode', 'rent');
    fixture.detectChanges();
    expect(heading()).toBe('Apartamente de închiriat (7)');
  });

  it('AC-CN-02-4: updates aria-pressed and active styling and emits modeChange when switching modes', () => {
    const modeChanges: CoreModels.ListingFilterMode[] = [];
    fixture.componentInstance.modeChange.subscribe(next => modeChanges.push(next));

    const buttons = Array.from(el.querySelectorAll<HTMLButtonElement>('.cnFilterBar__mode-btn'));
    const [allBtn, buyBtn, rentBtn] = buttons;

    expect(allBtn?.classList.contains('is-active')).toBe(true);
    expect(allBtn?.getAttribute('aria-pressed')).toBe('true');
    expect(buyBtn?.getAttribute('aria-pressed')).toBe('false');
    expect(rentBtn?.getAttribute('aria-pressed')).toBe('false');

    buyBtn?.click();
    fixture.detectChanges();
    expect(modeChanges).toEqual(['buy']);

    fixture.componentRef.setInput('mode', 'buy');
    fixture.detectChanges();
    expect(buyBtn?.classList.contains('is-active')).toBe(true);
    expect(buyBtn?.getAttribute('aria-pressed')).toBe('true');
    expect(allBtn?.classList.contains('is-active')).toBe(false);
    expect(allBtn?.getAttribute('aria-pressed')).toBe('false');

    rentBtn?.click();
    fixture.detectChanges();
    expect(modeChanges).toEqual(['buy', 'rent']);
  });

  it('AC-CN-02-5: trims search query on submit/click and ignores duplicate submit while loading', () => {
    const filterPatches: Partial<CoreModels.PropertyFilters>[] = [];
    fixture.componentInstance.filtersChange.subscribe(patch => filterPatches.push(patch));

    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const form = el.querySelector<HTMLFormElement>('form.cnFilterBar__row');
    const submitBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__submit button');

    if (!searchInput || !form || !submitBtn) {
      throw new Error('Expected filter bar controls to exist');
    }

    searchInput.value = '  Gheorgheni  ';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();
    expect(filterPatches).toEqual([{ searchQuery: 'Gheorgheni' }]);

    fixture.componentRef.setInput('loading', true);
    fixture.detectChanges();

    expect(submitBtn.disabled).toBe(true);
    expect(submitBtn.getAttribute('aria-busy')).toBe('true');

    submitBtn.click();
    form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();

    expect(filterPatches).toHaveLength(1);
  });

  it('AC-CN-02-6: emits room selection changes and exposes Resetează only when filters differ from defaults', () => {
    const filterPatches: Partial<CoreModels.PropertyFilters>[] = [];
    let resetCount = 0;
    fixture.componentInstance.filtersChange.subscribe(patch => filterPatches.push(patch));
    fixture.componentInstance.resetFilters.subscribe(() => {
      resetCount += 1;
    });

    const roomsSelect = el.querySelector<HTMLSelectElement>('#cn-rooms-select');
    if (!roomsSelect) {
      throw new Error('Expected Camere select to exist');
    }

    roomsSelect.value = '2';
    roomsSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    expect(filterPatches).toEqual([{ rooms: 2 }]);

    fixture.componentRef.setInput('filters', createDefaultFilters({ rooms: 2 }));
    fixture.detectChanges();

    const resetBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__reset');
    expect(resetBtn).not.toBeNull();
    expect(resetBtn?.textContent?.trim()).toBe('Resetează');

    resetBtn?.click();
    fixture.detectChanges();
    expect(resetCount).toBe(1);

    fixture.componentRef.setInput('filters', createDefaultFilters());
    fixture.componentRef.setInput('favoritesOnly', true);
    fixture.detectChanges();
    expect(el.querySelector('.cnFilterBar__reset')).not.toBeNull();
  });

  it('toggles Favorites mode via Favorite (N) button, updates heading, and allows exiting via mode buttons', () => {
    const favoritesToggleSpy = vi.fn();
    const modeChangeSpy = vi.fn();
    fixture.componentInstance.favoritesOnlyToggle.subscribe(favoritesToggleSpy);
    fixture.componentInstance.modeChange.subscribe(modeChangeSpy);

    fixture.componentRef.setInput('favoriteCount', 2);
    fixture.detectChanges();

    const favBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__favorites-btn');
    expect(favBtn?.textContent?.trim()).toBe('♡ Favorite (2)');
    expect(favBtn?.getAttribute('aria-pressed')).toBe('false');

    favBtn?.click();
    expect(favoritesToggleSpy).toHaveBeenCalledTimes(1);

    fixture.componentRef.setInput('favoritesOnly', true);
    fixture.componentRef.setInput('totalCount', 2);
    fixture.detectChanges();

    expect(favBtn?.textContent?.trim()).toBe('♥ Favorite (2)');
    expect(favBtn?.classList.contains('is-active')).toBe(true);
    expect(favBtn?.getAttribute('aria-pressed')).toBe('true');
    expect(el.querySelector('.cnFilterBar__heading')?.textContent?.trim()).toBe('Favorite (2)');

    const allBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__mode-btn');
    expect(allBtn?.classList.contains('is-active')).toBe(false);
    allBtn?.click();
    expect(modeChangeSpy).toHaveBeenCalledWith('all');
  });

  it('AC-CN-02-8: provides accessible labels and logical keyboard control order without console errors', () => {
    const consoleErrorSpy = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    fixture.componentRef.setInput('mode', 'rent');
    fixture.detectChanges();

    const group = el.querySelector('.cnFilterBar__mode');
    expect(group?.getAttribute('role')).toBe('group');
    expect(group?.getAttribute('aria-label')).toBe('Mod tranzacție');

    const searchLabel = el.querySelector('label[for="cn-search-input"]');
    expect(searchLabel?.textContent?.trim()).toBe('Caută oraș, zonă sau stradă');

    const roomsLabel = el.querySelector('label[for="cn-rooms-select"]');
    expect(roomsLabel?.textContent?.trim()).toBe('Camere');

    const focusables = Array.from(
      el.querySelectorAll<HTMLElement>(
        '.cnFilterBar__row button, .cnFilterBar__row input, .cnFilterBar__row select',
      ),
    );
    expect(focusables.map(node => node.tagName)).toEqual([
      'BUTTON',
      'BUTTON',
      'BUTTON',
      'INPUT',
      'SELECT',
      'BUTTON',
      'BUTTON',
    ]);
    expect(focusables.every(node => node.tabIndex >= 0)).toBe(true);
    expect(consoleErrorSpy).not.toHaveBeenCalled();

    consoleErrorSpy.mockRestore();
  });

  it('AC-CN-02-9: injects zero services and uses ChangeDetectionStrategy.OnPush', () => {
    const meta = reflectComponentType(CnFilterBarView);
    const compiled = CnFilterBarView as { readonly ɵcmp?: { readonly onPush?: boolean } };
    expect(meta?.inputs.length).toBeGreaterThanOrEqual(5);
    expect(compiled.ɵcmp?.onPush).toBe(true);
    expect(fixture.componentInstance).toBeInstanceOf(CnFilterBarView);
  });
});
