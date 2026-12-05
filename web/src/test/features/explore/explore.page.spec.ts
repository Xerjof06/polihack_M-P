import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpAgent } from '@ag-ui/client';
import { provideCopilotKit } from '@copilotkit/angular';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CnExplorePage } from '@App/features/explore/pages/explore/explore.page';
import { CnMockPropertiesApiService } from '@App/features/explore/services/mock-properties-api.service';
import { CnMockViewingsApiService } from '@App/features/explore/services/mock-viewings-api.service';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { MOCK_LATENCY_MS } from '@Core/services/mocks/base-mock-api.service';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';
import { CnViewingsApiService } from '@Core/services/viewings-api.service';

const NEIGHBORHOODS_FIXTURE: readonly CoreModels.Neighborhood[] = [
  {
    id: 'gheorgheni',
    name: 'Gheorgheni',
    city: 'Cluj-Napoca',
    avgRentPerSqm: 11.5,
    avgBuyPerSqm: 2750,
    developmentPotentialScore: 8,
    quietnessScore: 8,
    transitScore: 9,
    upcomingProjects: ['Extindere Iulius Parc'],
  },
];

const PROPERTIES_FIXTURE: readonly CoreModels.Property[] = [
  {
    id: 'prop-cj-01',
    title: 'Apartament scandinav luminos lângă Iulius Parc',
    mode: 'rent',
    price: 620,
    sqm: 52,
    rooms: 2,
    floor: 3,
    totalFloors: 6,
    hasElevator: true,
    buildYear: 2019,
    neighborhoodId: 'gheorgheni',
    neighborhoodName: 'Gheorgheni',
    address: 'Str. Vaida Voevod 58',
    lat: 46.77,
    lng: 23.62,
    heatingType: 'central_own',
    insulated: true,
    petFriendly: true,
    workFromHomeReady: true,
    naturalLightScore: 9,
    cozyScore: 9,
    vibeTags: ['cozy', 'scandinavian'],
    images: ['/images/properties/prop-cj-01.jpg'],
    description: 'Living luminos și cald.',
    redFlags: [],
    ownerContact: 'Andreea',
    vibeMatchPercent: 95,
    fairPriceVerdict: 'great_deal',
    deltaPercent: -8.2,
  },
];

describe('CnExplorePage', () => {
  let httpTesting: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnExplorePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideCopilotKit({
          selfManagedAgents: {
            default: new HttpAgent({ url: CoreConstants.API_ENDPOINTS.AgentAgUi }),
          },
          enableInspector: false,
        }),
      ],
    }).compileComponents();

    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('loads neighborhoods, properties, and renders the 70/30 workspace with horizontal cards and docked assistant', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();

    httpTesting.expectOne(CoreConstants.API_ENDPOINTS.Neighborhoods).flush(NEIGHBORHOODS_FIXTURE);
    httpTesting.expectOne(CoreConstants.API_ENDPOINTS.Viewings).flush([]);
    httpTesting
      .expectOne(req => req.url === CoreConstants.API_ENDPOINTS.Properties)
      .flush(PROPERTIES_FIXTURE);

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(1);
    expect(el.querySelector('.cnAssistantDock')).not.toBeNull();
    expect(el.querySelector('.cnPropertyCard__vibe')).toBeNull();
    expect(el.querySelector('.cnPropertyCard__verdict')).toBeNull();
    expect(el.querySelector('.cnPropertyCard__price')?.textContent?.trim()).toBe('620 €');
    expect(el.querySelector('.cnPropertyCard__mode')?.textContent?.trim()).toBe('De închiriat');
  });

  it('renders an error notice when property search fails', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();

    httpTesting.expectOne(CoreConstants.API_ENDPOINTS.Neighborhoods).flush(NEIGHBORHOODS_FIXTURE);
    httpTesting.expectOne(CoreConstants.API_ENDPOINTS.Viewings).flush([]);
    httpTesting
      .expectOne(req => req.url === CoreConstants.API_ENDPOINTS.Properties)
      .flush(
        { detail: 'Backend indisponibil' },
        { status: 503, statusText: 'Service Unavailable' },
      );

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('cn-notice')).not.toBeNull();
  });
});

describe('CnExplorePage with CN-01 Mock Service', () => {
  let httpTesting: HttpTestingController;
  let propertiesApi: CnPropertiesApiService;

  beforeEach(async () => {
    vi.useFakeTimers();
    await TestBed.configureTestingModule({
      imports: [CnExplorePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CnPropertiesApiService, useClass: CnMockPropertiesApiService },
        { provide: CnViewingsApiService, useClass: CnMockViewingsApiService },
        provideCopilotKit({
          selfManagedAgents: {
            default: new HttpAgent({ url: CoreConstants.API_ENDPOINTS.AgentAgUi }),
          },
          enableInspector: false,
        }),
      ],
    }).compileComponents();

    httpTesting = TestBed.inject(HttpTestingController);
    propertiesApi = TestBed.inject(CnPropertiesApiService);
  });

  afterEach(() => {
    httpTesting.verify();
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  async function settleMockResponse(detect: () => void): Promise<void> {
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    detect();
  }

  it('AC-CN-02-3 & AC-CN-02-4: updates live count heading and filters between Toate, Cumpărare, and Închiriere', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const heading = (): string =>
      el.querySelector('.cnFilterBar__heading')?.textContent?.trim() ?? '';
    const cardsCount = (): number => el.querySelectorAll('.cnPropertyCard').length;
    const [allBtn, buyBtn, rentBtn] = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnFilterBar__mode-btn'),
    );

    const totalCount = cardsCount();
    expect(totalCount).toBeGreaterThan(0);
    expect(heading()).toBe(`Toate apartamentele (${totalCount})`);
    expect(el.querySelector('.cnPropertyCard__vibe')).toBeNull();
    expect(el.querySelector('.cnPropertyCard__verdict')).toBeNull();

    const priceTexts = Array.from(el.querySelectorAll('.cnPropertyCard__price')).map(
      node => node.textContent?.trim() ?? '',
    );
    expect(priceTexts.every(text => !text.includes('/lună'))).toBe(true);
    expect(priceTexts.some(text => text === '265.000 €' || text === '148.000 €')).toBe(true);
    expect(priceTexts.some(text => text === '650 €')).toBe(true);
    expect(el.querySelectorAll('.cnPropertyCard__mode').length).toBe(totalCount);

    const titleTexts = Array.from(el.querySelectorAll('.cnPropertyCard__title')).map(
      node => node.textContent?.trim() ?? '',
    );
    expect(titleTexts.every(title => !/\bAp\./i.test(title))).toBe(true);

    buyBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const buyCount = cardsCount();
    expect(buyCount).toBeGreaterThan(0);
    expect(buyCount).toBeLessThan(totalCount);
    expect(heading()).toBe(`Apartamente de cumpărat (${buyCount})`);
    expect(el.querySelectorAll('.cnPropertyCard__mode').length).toBe(0);

    rentBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const rentCount = cardsCount();
    expect(rentCount).toBeGreaterThan(0);
    expect(buyCount + rentCount).toBe(totalCount);
    expect(heading()).toBe(`Apartamente de închiriat (${rentCount})`);
    expect(el.querySelectorAll('.cnPropertyCard__mode').length).toBe(0);

    allBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(cardsCount()).toBe(totalCount);
    expect(heading()).toBe(`Toate apartamentele (${totalCount})`);
    expect(el.querySelectorAll('.cnPropertyCard__mode').length).toBe(totalCount);
  });

  it('AC-CN-02-5: searches trimmed neighborhood names (with and without diacritics) and ignores duplicate click while loading', async () => {
    expect(propertiesApi).toBeInstanceOf(CnMockPropertiesApiService);
    const searchSpy = vi.spyOn(propertiesApi, 'searchProperties');

    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const form = el.querySelector<HTMLFormElement>('form.cnFilterBar__row');
    const submitBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__submit button');

    if (!searchInput || !form || !submitBtn) {
      throw new Error('Expected filter bar controls to exist');
    }

    searchSpy.mockClear();

    searchInput.value = '  Gheorgheni  ';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();

    expect(submitBtn.disabled).toBe(true);
    submitBtn.click();
    fixture.detectChanges();
    expect(searchSpy).toHaveBeenCalledTimes(1);
    expect(searchSpy.mock.calls[0]?.[0].searchQuery).toBe('Gheorgheni');

    await settleMockResponse(() => fixture.detectChanges());

    const gheorgheniCards = Array.from(el.querySelectorAll('.cnPropertyCard__meta'));
    expect(gheorgheniCards.length).toBeGreaterThan(0);
    expect(gheorgheniCards.every(node => node.textContent?.includes('Gheorgheni'))).toBe(true);

    searchInput.value = 'manastur';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    submitBtn.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const manasturCards = Array.from(el.querySelectorAll('.cnPropertyCard__meta'));
    expect(manasturCards.length).toBeGreaterThan(0);
    expect(manasturCards.every(node => node.textContent?.includes('Mănăștur'))).toBe(true);
  });

  it('AC-CN-02-6: filters by Camere dropdown (2 and 3+) and restores full list with Resetează', async () => {
    const searchSpy = vi.spyOn(propertiesApi, 'searchProperties');

    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const initialCount = el.querySelectorAll('.cnPropertyCard').length;
    const roomsSelect = el.querySelector<HTMLSelectElement>('#cn-rooms-select');
    if (!roomsSelect) {
      throw new Error('Expected Camere select to exist');
    }

    roomsSelect.value = '2';
    roomsSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(searchSpy.mock.calls.at(-1)?.[0].rooms).toBe(2);
    const twoRoomCards = el.querySelectorAll('.cnPropertyCard').length;
    expect(twoRoomCards).toBeGreaterThan(0);
    expect(twoRoomCards).toBeLessThan(initialCount);

    roomsSelect.value = '3';
    roomsSelect.dispatchEvent(new Event('change'));
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(searchSpy.mock.calls.at(-1)?.[0].rooms).toBe(3);
    const threePlusCards = el.querySelectorAll('.cnPropertyCard').length;
    expect(threePlusCards).toBeGreaterThan(0);
    expect(threePlusCards).toBeLessThan(initialCount);

    const resetBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__reset');
    expect(resetBtn).not.toBeNull();
    resetBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(initialCount);
    expect(el.querySelector('.cnFilterBar__reset')).toBeNull();
  });

  it('AC-CN-02-7: shows danger notice on __error__, keeps input intact, re-enables Filtrează, and retries cleanly', async () => {
    const searchSpy = vi.spyOn(propertiesApi, 'searchProperties');

    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const submitBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__submit button');
    if (!searchInput || !submitBtn) {
      throw new Error('Expected search input and submit button to exist');
    }

    searchInput.value = '__error__';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    submitBtn.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const notice = el.querySelector('cn-notice');
    expect(notice).not.toBeNull();
    expect(notice?.classList.contains('cnNotice--danger')).toBe(true);
    expect(notice?.textContent).toContain('Încearcă din nou.');
    expect(submitBtn.disabled).toBe(false);
    expect(searchInput.value).toBe('__error__');

    const callsBeforeRetry = searchSpy.mock.calls.length;
    submitBtn.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(searchSpy.mock.calls.length).toBe(callsBeforeRetry + 1);
    expect(el.querySelector('cn-notice')?.classList.contains('cnNotice--danger')).toBe(true);

    searchInput.value = 'Gheorgheni';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    submitBtn.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(el.querySelector('cn-notice')).toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard').length).toBeGreaterThan(0);
  });

  it('AC-CN-03-5 & AC-CN-03-6: opens detail view with focused heading and returns to feed preserving active filters', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const submitBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__submit button');
    if (!searchInput || !submitBtn) {
      throw new Error('Expected search input and submit button to exist');
    }

    searchInput.value = 'Centru';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    submitBtn.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const filteredCount = el.querySelectorAll('.cnPropertyCard').length;
    expect(filteredCount).toBeGreaterThan(0);

    const firstCard = el.querySelector<HTMLElement>('.cnPropertyCard');
    firstCard?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const detailHeading = el.querySelector<HTMLHeadingElement>('.cnPropertyDetail__title');
    expect(detailHeading).not.toBeNull();
    expect(document.activeElement).toBe(detailHeading);

    const backButton = el.querySelector<HTMLButtonElement>('.cnPropertyDetail__topbar button');
    backButton?.click();
    fixture.detectChanges();

    expect(el.querySelector('.cnPropertyDetail')).toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(filteredCount);
    expect(el.querySelector<HTMLInputElement>('#cn-search-input')?.value).toBe('Centru');
  });

  it('AC-CN-03-7: restores the listing feed when clicking Resetează filtrele from the empty state', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const initialCount = el.querySelectorAll('.cnPropertyCard').length;
    expect(initialCount).toBeGreaterThan(0);

    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const submitBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__submit button');
    if (!searchInput || !submitBtn) {
      throw new Error('Expected search input and submit button to exist');
    }

    searchInput.value = 'inexistent-xyz';
    searchInput.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    submitBtn.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(el.querySelector('.cnPropertyGrid__empty')).not.toBeNull();

    const resetButton = el.querySelector<HTMLButtonElement>('.cnPropertyGrid__empty button');
    resetButton?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    expect(el.querySelector('.cnPropertyGrid__empty')).toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(initialCount);
  });
});
