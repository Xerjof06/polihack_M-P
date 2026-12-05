import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { PLACEHOLDER_PROPERTY_IMAGE } from '@App/features/explore/helpers/property-display.helper';
import { CnBasePropertyView } from '@App/features/explore/pages/explore/views/base-property.view';
import { CnPropertyGridView } from '@App/features/explore/pages/explore/views/property-grid/property-grid.view';
import type { CoreModels } from '@Core/models';

const RENT_PROPERTY: CoreModels.Property = {
  id: 'prop-cj-29',
  title: 'Ap. 2 camere, Str. Napoca',
  mode: 'rent',
  price: 650,
  sqm: 56,
  rooms: 2,
  floor: 3,
  totalFloors: 4,
  hasElevator: true,
  buildYear: 2018,
  neighborhoodId: 'centru',
  neighborhoodName: 'Centru',
  address: 'Str. Napoca nr. 14, Centru',
  lat: 46.7688,
  lng: 23.5881,
  heatingType: 'central_own',
  insulated: true,
  petFriendly: false,
  workFromHomeReady: true,
  naturalLightScore: 9,
  cozyScore: 9,
  vibeTags: ['modern', 'cozy'],
  images: ['/images/properties/prop-cj-29.jpg'],
  description:
    'Mobilat modern în inima Clujului, la 2 minute de Piața Unirii. Living luminos, bucătărie complet utilată.',
  redFlags: [],
  ownerContact: 'Irina V.',
  vibeMatchPercent: 95,
  fairPriceVerdict: 'great_deal',
  deltaPercent: -12.5,
};

const BUY_PROPERTY: CoreModels.Property = {
  id: 'prop-cj-30',
  title: 'Ap. 3 camere, Calea Florești',
  mode: 'buy',
  price: 148000,
  sqm: 70,
  rooms: 3,
  floor: 2,
  totalFloors: 8,
  hasElevator: true,
  buildYear: 2017,
  neighborhoodId: 'manastur',
  neighborhoodName: 'Mănăștur',
  address: 'Calea Florești nr. 64, Mănăștur',
  lat: 46.7567,
  lng: 23.5538,
  heatingType: 'central_own',
  insulated: true,
  petFriendly: true,
  workFromHomeReady: true,
  naturalLightScore: 8,
  cozyScore: 8,
  vibeTags: ['modern', 'cozy'],
  images: ['/images/properties/prop-cj-30.jpg'],
  description:
    'Centrală proprie în condensare, compartimentare decomandată cu 3 camere și două balcoane.',
  redFlags: [],
  ownerContact: 'Bogdan C.',
  vibeMatchPercent: 91,
  fairPriceVerdict: 'great_deal',
  deltaPercent: -9.8,
};

const BROKEN_IMAGE_PROPERTY: CoreModels.Property = {
  ...BUY_PROPERTY,
  id: 'prop-cj-36',
  title: 'Ap. 2 camere cu terasă, Str. Bună Ziua',
  images: ['/images/properties/missing-photo-fallback.jpg'],
};

const EMPTY_IMAGE_PROPERTY: CoreModels.Property = {
  ...RENT_PROPERTY,
  id: 'prop-empty-img',
  title: 'Ap. fără imagini',
  images: [],
};

describe('CnPropertyGridView', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnPropertyGridView],
    }).compileComponents();
  });

  function createView(options: {
    properties?: readonly CoreModels.Property[];
    favoriteIds?: readonly string[];
    comparisonIds?: readonly string[];
    activeMode?: CoreModels.ListingFilterMode;
    loading?: boolean;
  }) {
    const fixture = TestBed.createComponent(CnPropertyGridView);
    fixture.componentRef.setInput('properties', options.properties ?? []);
    fixture.componentRef.setInput('favoriteIds', options.favoriteIds ?? []);
    fixture.componentRef.setInput('comparisonIds', options.comparisonIds ?? []);
    fixture.componentRef.setInput('activeMode', options.activeMode ?? 'all');
    fixture.componentRef.setInput('loading', options.loading ?? false);
    fixture.detectChanges();

    return fixture;
  }

  it('AC-CN-03-1: renders 3 skeleton placeholders while loading without flashing empty state', () => {
    const fixture = createView({ properties: [], loading: true });
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelectorAll('cn-skeleton').length).toBe(3);
    expect(el.querySelector('.cnPropertyGrid__empty')).toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(0);
  });

  it('AC-CN-03-2: renders horizontal cards with formatted rent/buy prices, dot-separated metadata, clamped description, transaction pills, and zero Vibe badges', () => {
    const fixture = createView({ properties: [RENT_PROPERTY, BUY_PROPERTY] });
    const el = fixture.nativeElement as HTMLElement;
    const cards = Array.from(el.querySelectorAll('.cnPropertyCard'));

    expect(cards.length).toBe(2);
    expect(el.querySelector('.cnPropertyCard__vibe')).toBeNull();
    expect(el.querySelector('.cnPropertyCard__tags')).toBeNull();
    expect(el.textContent).not.toContain('Vibe ');

    const rentCard = cards[0];
    expect(rentCard?.querySelector('.cnPropertyCard__title')?.textContent?.trim()).toBe(
      'Ap. 2 camere, Str. Napoca',
    );
    expect(rentCard?.querySelector('.cnPropertyCard__price')?.textContent?.trim()).toBe('650 €');
    expect(rentCard?.querySelector('.cnPropertyCard__meta')?.textContent?.trim()).toBe(
      'Centru · 56 mp · Etaj 3 · Mobilat modern',
    );
    expect(rentCard?.querySelector('.cnPropertyCard__description')?.textContent).toContain(
      'Mobilat modern',
    );
    expect(rentCard?.querySelector('.cnPropertyCard__mode')?.textContent?.trim()).toBe(
      'De închiriat',
    );
    expect(rentCard?.querySelector('.cnPropertyCard__mode')?.classList.contains('is-rent')).toBe(
      true,
    );

    const buyCard = cards[1];
    expect(buyCard?.querySelector('.cnPropertyCard__title')?.textContent?.trim()).toBe(
      'Ap. 3 camere, Calea Florești',
    );
    expect(buyCard?.querySelector('.cnPropertyCard__price')?.textContent?.trim()).toBe('148.000 €');
    expect(buyCard?.querySelector('.cnPropertyCard__meta')?.textContent?.trim()).toBe(
      'Mănăștur · 70 mp · Etaj 2 · Centrală proprie',
    );
    expect(buyCard?.querySelector('.cnPropertyCard__mode')?.textContent?.trim()).toBe('De vânzare');
    expect(buyCard?.querySelector('.cnPropertyCard__mode')?.classList.contains('is-buy')).toBe(
      true,
    );
  });

  it('hides redundant transaction mode pills when activeMode is buy or rent', () => {
    const buyFixture = createView({ properties: [BUY_PROPERTY], activeMode: 'buy' });
    expect(
      (buyFixture.nativeElement as HTMLElement).querySelector('.cnPropertyCard__mode'),
    ).toBeNull();

    const rentFixture = createView({ properties: [RENT_PROPERTY], activeMode: 'rent' });
    expect(
      (rentFixture.nativeElement as HTMLElement).querySelector('.cnPropertyCard__mode'),
    ).toBeNull();
  });

  it('AC-CN-03-3: swaps empty or broken image URLs to placeholder.jpg without looping error events', () => {
    const fixture = createView({ properties: [EMPTY_IMAGE_PROPERTY, BROKEN_IMAGE_PROPERTY] });
    const el = fixture.nativeElement as HTMLElement;
    const images = Array.from(el.querySelectorAll<HTMLImageElement>('.cnPropertyCard__img'));

    expect(images.length).toBe(2);
    expect(images[0]?.getAttribute('src')).toBe(PLACEHOLDER_PROPERTY_IMAGE);

    const brokenImg = images[1];
    expect(brokenImg?.getAttribute('src')).toBe('/images/properties/missing-photo-fallback.jpg');

    brokenImg?.dispatchEvent(new Event('error'));
    fixture.detectChanges();
    expect(brokenImg?.getAttribute('src')).toBe(PLACEHOLDER_PROPERTY_IMAGE);

    brokenImg?.dispatchEvent(new Event('error'));
    fixture.detectChanges();
    expect(brokenImg?.getAttribute('src')).toBe(PLACEHOLDER_PROPERTY_IMAGE);
  });

  it('AC-CN-03-4: clicking Favorit or Compară emits their outputs and toggles active state without emitting selectProperty', () => {
    const fixture = createView({ properties: [RENT_PROPERTY] });
    const selectSpy = vi.fn();
    const favoriteSpy = vi.fn();
    const compareSpy = vi.fn();

    fixture.componentInstance.selectProperty.subscribe(selectSpy);
    fixture.componentInstance.toggleFavorite.subscribe(favoriteSpy);
    fixture.componentInstance.toggleCompare.subscribe(compareSpy);

    const el = fixture.nativeElement as HTMLElement;
    const buttons = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnPropertyCard__action-btn'),
    );
    expect(buttons.length).toBe(2);

    buttons[0]?.click();
    buttons[1]?.click();

    expect(favoriteSpy).toHaveBeenCalledWith('prop-cj-29');
    expect(compareSpy).toHaveBeenCalledWith('prop-cj-29');
    expect(selectSpy).not.toHaveBeenCalled();

    fixture.componentRef.setInput('favoriteIds', ['prop-cj-29']);
    fixture.componentRef.setInput('comparisonIds', ['prop-cj-29']);
    fixture.detectChanges();

    expect(buttons[0]?.classList.contains('is-active')).toBe(true);
    expect(buttons[1]?.classList.contains('is-active')).toBe(true);
  });

  it('AC-CN-03-5: emits selectProperty when clicking the card or pressing Enter/Space on it', () => {
    const fixture = createView({ properties: [RENT_PROPERTY] });
    const selectSpy = vi.fn();
    fixture.componentInstance.selectProperty.subscribe(selectSpy);

    const card = (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>(
      '.cnPropertyCard',
    );
    expect(card).not.toBeNull();

    card?.click();
    card?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    card?.dispatchEvent(new KeyboardEvent('keydown', { key: ' ', bubbles: true }));

    expect(selectSpy).toHaveBeenCalledTimes(3);
    expect(selectSpy).toHaveBeenCalledWith('prop-cj-29');
  });

  it('AC-CN-03-7: displays calm empty state with Resetează filtrele button when zero listings match', () => {
    const fixture = createView({ properties: [], loading: false });
    const resetSpy = vi.fn();
    fixture.componentInstance.resetFilters.subscribe(resetSpy);

    const el = fixture.nativeElement as HTMLElement;
    const emptyState = el.querySelector('.cnPropertyGrid__empty');
    expect(emptyState).not.toBeNull();
    expect(emptyState?.textContent).toContain('Nicio locuință nu corespunde');

    const resetButton = emptyState?.querySelector<HTMLButtonElement>('button');
    expect(resetButton?.textContent?.trim()).toBe('Resetează filtrele');
    resetButton?.click();

    expect(resetSpy).toHaveBeenCalledTimes(1);
  });

  it('AC-CN-03-8 & AC-CN-03-9: renders cleanly as a dumb view with zero service dependencies and responsive host structure', () => {
    const fixture = createView({ properties: [RENT_PROPERTY, BUY_PROPERTY] });
    const el = fixture.nativeElement as HTMLElement;

    expect(fixture.componentInstance).toBeInstanceOf(CnBasePropertyView);
    expect(el.classList.contains('cnPropertyGrid')).toBe(true);
    expect(el.querySelector('.cnPropertyGrid__items')).not.toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard__media').length).toBe(2);
    expect(el.querySelectorAll('.cnPropertyCard__body').length).toBe(2);
  });
});
