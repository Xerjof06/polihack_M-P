import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpAgent, EventType } from '@ag-ui/client';
import { CopilotKit, provideCopilotKit } from '@copilotkit/angular';
import { By } from '@angular/platform-browser';
import { of } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CnExplorePage } from '@App/features/explore/pages/explore/explore.page';
import { CnPropertyGridView } from '@App/features/explore/pages/explore/views/property-grid/property-grid.view';
import { CnMockPropertiesApiService } from '@App/features/explore/services/mock-properties-api.service';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';
import { MOCK_AGENT_STEP_DELAY_MS } from '@Core/services/mocks/base-mock-ag-ui.agent';
import { MOCK_LATENCY_MS } from '@Core/services/mocks/base-mock-api.service';
import { CnMockAgUiAgent } from '@Core/services/mocks/mock-ag-ui.agent';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';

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

  it('saves apartments and houses across modes into Favorites section and removes compare/viewing buttons from listing UI', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const el = fixture.nativeElement as HTMLElement;
    const [allBtn, buyBtn, rentBtn] = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnFilterBar__mode-btn'),
    );
    const favToggleBtn = el.querySelector<HTMLButtonElement>('.cnFilterBar__favorites-btn');
    expect(favToggleBtn?.textContent?.trim()).toBe('♡ Favorite (0)');

    buyBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const firstBuyFavBtn = el.querySelector<HTMLButtonElement>('.cnPropertyCard__action-btn');
    expect(el.querySelectorAll('.cnPropertyCard__action-btn').length).toBe(
      el.querySelectorAll('.cnPropertyCard').length,
    );
    expect(el.textContent).not.toContain('+ Compară');
    firstBuyFavBtn?.click();
    fixture.detectChanges();
    expect(favToggleBtn?.textContent?.trim()).toBe('♡ Favorite (1)');

    rentBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());

    const firstRentFavBtn = el.querySelector<HTMLButtonElement>('.cnPropertyCard__action-btn');
    firstRentFavBtn?.click();
    fixture.detectChanges();
    expect(favToggleBtn?.textContent?.trim()).toBe('♡ Favorite (2)');

    favToggleBtn?.click();
    fixture.detectChanges();

    expect(el.querySelector('.cnFilterBar__heading')?.textContent?.trim()).toBe('Favorite (2)');
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(2);
    expect(el.querySelectorAll('.cnPropertyCard__mode').length).toBe(2);

    el.querySelector<HTMLButtonElement>('.cnPropertyCard__action-btn')?.click();
    fixture.detectChanges();
    expect(el.querySelector('.cnFilterBar__heading')?.textContent?.trim()).toBe('Favorite (1)');
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(1);

    allBtn?.click();
    fixture.detectChanges();
    await settleMockResponse(() => fixture.detectChanges());
    expect(el.querySelectorAll('.cnPropertyCard').length).toBeGreaterThan(2);
  });
});

describe('CnExplorePage Assistant Dock Flow (CN-05)', () => {
  beforeEach(async () => {
    vi.useFakeTimers();
    await TestBed.configureTestingModule({
      imports: [CnExplorePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CnPropertiesApiService, useClass: CnMockPropertiesApiService },
        provideCopilotKit({
          selfManagedAgents: {
            default: new CnMockAgUiAgent({ agentId: 'default' }),
          },
          enableInspector: false,
        }),
      ],
    }).compileComponents();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function settleAgentTurn(detect: () => void): Promise<void> {
    await vi.advanceTimersByTimeAsync(MOCK_AGENT_STEP_DELAY_MS + 50);
    await Promise.resolve();
    detect();
  }

  it('AC-CN-05-4 & AC-CN-05-6: renders PreferenceQuestionCard on broad prompt, locks chosen option, advances turn, and resets via Conversație nouă', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = 'Vreau să caut o locuință';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    sendBtn.click();
    fixture.detectChanges();
    expect(el.querySelector('[role="status"]')).not.toBeNull();

    await settleAgentTurn(() => fixture.detectChanges());

    const firstQuestionCard = el.querySelector('.cnA2uiCard--question');
    expect(firstQuestionCard).not.toBeNull();

    const rentOption = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard__option'),
    ).find(btn => btn.textContent?.includes('De închiriat'));
    expect(rentOption).toBeDefined();

    rentOption?.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    expect(firstQuestionCard?.classList.contains('is-answered')).toBe(true);
    expect(rentOption?.classList.contains('is-selected')).toBe(true);
    expect(el.querySelectorAll('.cnA2uiCard--question').length).toBe(2);

    const resetBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__reset');
    resetBtn?.click();
    fixture.detectChanges();

    expect(el.querySelectorAll('.cnAssistantDock__bubble').length).toBe(1);
    expect(el.querySelectorAll('.cnA2uiCard--question').length).toBe(0);
    expect(el.querySelectorAll('.cnAssistantDock__chip').length).toBe(4);
    expect(document.activeElement).toBe(textarea);
  });

  it('AC-CN-05-7: recovers cleanly from __agent_error__, shows danger notice, and allows a follow-up prompt', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = '__agent_error__';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    sendBtn.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    const notice = el.querySelector('cn-notice');
    expect(notice).not.toBeNull();
    expect(notice?.classList.contains('cnNotice--danger')).toBe(true);
    expect(el.querySelector('[role="status"]')).toBeNull();

    textarea.value = '2 camere în Gheorgheni';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    expect(sendBtn.disabled).toBe(false);

    sendBtn.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    expect(el.querySelector('cn-notice')).toBeNull();
    expect(el.querySelectorAll('.cnAssistantDock__bubble.is-assistant').length).toBeGreaterThan(1);
  });
});

describe('CnExplorePage Bidirectional Sync & Inline Recommendations (CN-06)', () => {
  let propertiesApi: CnPropertiesApiService;
  let copilotKit: CopilotKit;

  beforeEach(async () => {
    vi.useFakeTimers();
    await TestBed.configureTestingModule({
      imports: [CnExplorePage],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: CnPropertiesApiService, useClass: CnMockPropertiesApiService },
        provideCopilotKit({
          selfManagedAgents: {
            default: new CnMockAgUiAgent({ agentId: 'default' }),
          },
          enableInspector: false,
        }),
      ],
    }).compileComponents();

    propertiesApi = TestBed.inject(CnPropertiesApiService);
    copilotKit = TestBed.inject(CopilotKit);
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  async function settleAgentTurn(detect: () => void): Promise<void> {
    await vi.advanceTimersByTimeAsync(MOCK_AGENT_STEP_DELAY_MS + 50);
    await Promise.resolve();
    detect();
  }

  it('AC-CN-06-1 & AC-CN-06-3: renders inline RecommendedPropertiesCard and syncs left filter bar and listings without redundant searchProperties calls', async () => {
    const searchSpy = vi.spyOn(propertiesApi, 'searchProperties');

    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    searchSpy.mockClear();

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = 'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();

    sendBtn.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    const recItems = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard--recommendations .cnA2uiCard__item'),
    );
    expect(recItems.length).toBeGreaterThanOrEqual(2);
    expect(recItems.length).toBeLessThanOrEqual(3);

    const recTitles = recItems.map(
      item => item.querySelector('.cnA2uiCard__item-title')?.textContent?.trim() ?? '',
    );
    expect(recTitles).toContain('Apartament 2 camere, Str. Albini');
    expect(recTitles).toContain('Apartament 2 camere, Str. Unirii');

    for (const item of recItems) {
      expect(item.querySelector('.cnA2uiCard__thumb')?.getAttribute('src')).toBeTruthy();
      expect(item.querySelector('.cnA2uiCard__meta')?.textContent).toContain('·');
      expect(item.querySelector('.cnA2uiCard__price')?.textContent).toContain('€');
      expect(item.querySelector('.cnA2uiCard__mode')?.textContent?.trim()).toBe('De închiriat');
    }

    const activeModeBtn = el.querySelector('.cnFilterBar__mode-btn.is-active');
    expect(activeModeBtn?.textContent?.trim()).toBe('Închiriere');
    expect(el.querySelector<HTMLSelectElement>('#cn-rooms-select')?.value).toBe('2');

    const leftCards = Array.from(el.querySelectorAll('.cnPropertyCard'));
    expect(leftCards.length).toBeGreaterThanOrEqual(2);
    expect(
      leftCards.every(
        card =>
          card.querySelector('.cnPropertyCard__meta')?.textContent?.includes('Gheorgheni') ?? false,
      ),
    ).toBe(true);
    expect(el.querySelector('.cnFilterBar__heading')?.textContent?.trim()).toBe(
      `Apartamente de închiriat (${leftCards.length})`,
    );
    expect(searchSpy).not.toHaveBeenCalled();
  });

  it('AC-CN-06-2: falls back broken recommendation thumbnails to placeholder.jpg', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = 'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    sendBtn.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    const firstThumb = el.querySelector<HTMLImageElement>(
      '.cnA2uiCard--recommendations .cnA2uiCard__thumb',
    );
    expect(firstThumb).not.toBeNull();
    firstThumb?.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    expect(firstThumb?.getAttribute('src')).toBe('/images/properties/placeholder.jpg');
  });

  it('AC-CN-06-4: clicking or pressing Enter on an inline recommendation opens CnPropertyDetailView and focuses its heading', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = 'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    sendBtn.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    const albiniCard = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard--recommendations .cnA2uiCard__item'),
    ).find(item => item.textContent?.includes('Apartament 2 camere, Str. Albini'));
    expect(albiniCard).toBeDefined();

    albiniCard?.click();
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const detailTitle = el.querySelector<HTMLHeadingElement>('.cnPropertyDetail__title');
    expect(detailTitle?.textContent?.trim()).toBe('Apartament 2 camere, Str. Albini');
    expect(document.activeElement).toBe(detailTitle);

    el.querySelector<HTMLButtonElement>('.cnPropertyDetail__topbar button')?.click();
    fixture.detectChanges();
    expect(el.querySelector('.cnPropertyDetail')).toBeNull();

    const uniriiCard = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard--recommendations .cnA2uiCard__item'),
    ).find(item => item.textContent?.includes('Apartament 2 camere, Str. Unirii'));
    uniriiCard?.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true }),
    );
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const uniriiHeading = el.querySelector<HTMLHeadingElement>('.cnPropertyDetail__title');
    expect(uniriiHeading?.textContent?.trim()).toBe('Apartament 2 camere, Str. Unirii');
    expect(document.activeElement).toBe(uniriiHeading);
  });

  it('AC-CN-06-5: syncs left filter bar mode changes and dismissed properties to the agent state snapshot before the next prompt', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const coreAgent = copilotKit.core.getAgent('default');
    if (!coreAgent) {
      throw new Error('Expected default CopilotKit agent');
    }
    const runSpy = vi.spyOn(coreAgent, 'run');

    const el = fixture.nativeElement as HTMLElement;
    const buyBtn = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnFilterBar__mode-btn'),
    ).find(btn => btn.textContent?.trim() === 'Cumpărare');
    buyBtn?.click();
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const gridView = fixture.debugElement.query(By.directive(CnPropertyGridView))
      .componentInstance as CnPropertyGridView;
    gridView.dismissProperty.emit('prop-cj-17');
    fixture.detectChanges();

    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = 'Ce opțiuni am?';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    sendBtn.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    expect(runSpy).toHaveBeenCalledTimes(1);
    const passedState = runSpy.mock.calls[0]?.[0].state as Partial<CoreModels.CozyNestSharedState>;
    expect(passedState.mode).toBe('buy');
    expect(passedState.filters?.mode).toBe('buy');
    expect(passedState.rejectedIds).toContain('prop-cj-17');
    expect(passedState.filters?.excludeIds).toContain('prop-cj-17');
  });

  it('AC-CN-06-6: renders FairPriceCard and PropertyComparator in editorial style without ✦, BETA, or viewing scheduling', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    for (const prompt of ['Compară opțiunile', 'Care este prețul corect?']) {
      textarea.value = prompt;
      textarea.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      sendBtn.click();
      fixture.detectChanges();
      await settleAgentTurn(() => fixture.detectChanges());
    }

    expect(el.textContent).toContain('Comparație');
    expect(el.textContent).toContain('Evaluare Fair-Price');
    expect(el.textContent).not.toContain('Confirmare vizionare');
    expect(el.textContent).not.toContain('Programează vizionare');
    expect(el.textContent).not.toContain('✦');
    expect(el.textContent).not.toContain('BETA');
  });

  it('AC-CN-06-7: clears _pendingA2UiCards on failed or cancelled runs so stale cards never attach to later messages', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const coreAgent = copilotKit.core.getAgent('default');
    if (!coreAgent) {
      throw new Error('Expected default CopilotKit agent');
    }

    const originalRun = coreAgent.run.bind(coreAgent);
    vi.spyOn(coreAgent, 'run').mockImplementationOnce(input => {
      const staleCard: CoreModels.FairPriceAnalysis = {
        propertyId: 'prop-cj-32',
        listingPrice: 620,
        pricePerSqm: 12.4,
        neighborhoodMedianPerSqm: 11.5,
        expectedFairPrice: 650,
        verdict: 'fair',
        deltaPercent: -4.6,
        suggestedNegotiationTarget: 600,
        negotiationArgument: 'Card expirat care nu trebuie să apară ulterior.',
        reasoningFactors: [],
      };

      return of(
        { type: EventType.RUN_STARTED, threadId: input.threadId, runId: input.runId },
        { type: EventType.STEP_STARTED, stepName: 'Analizez...' },
        {
          type: EventType.CUSTOM,
          name: 'a2ui',
          value: { type: 'FairPriceCard', analysis: staleCard },
        },
        { type: EventType.STEP_FINISHED, stepName: 'Analizez...' },
        { type: EventType.RUN_ERROR, message: 'Eroare simulată după card', code: 'mock-err' },
      ) as unknown as ReturnType<typeof originalRun>;
    });

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    if (!textarea || !sendBtn) {
      throw new Error('Expected assistant composer controls');
    }

    textarea.value = 'Declanșează eroare';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    sendBtn.click();
    await settleAgentTurn(() => fixture.detectChanges());

    expect(el.textContent).not.toContain('Evaluare Fair-Price');

    vi.spyOn(coreAgent, 'run').mockImplementationOnce(
      input =>
        of(
          { type: EventType.RUN_STARTED, threadId: input.threadId, runId: input.runId },
          { type: EventType.STEP_STARTED, stepName: 'Anulat' },
          {
            type: EventType.CUSTOM,
            name: 'a2ui',
            value: {
              type: 'FairPriceCard',
              analysis: {
                propertyId: 'prop-cj-32',
                listingPrice: 620,
                pricePerSqm: 12.4,
                neighborhoodMedianPerSqm: 11.5,
                expectedFairPrice: 650,
                verdict: 'fair',
                deltaPercent: -4.6,
                suggestedNegotiationTarget: 600,
                negotiationArgument: 'Card anulat.',
                reasoningFactors: [],
              },
            },
          },
          { type: EventType.STEP_FINISHED, stepName: 'Anulat' },
          {
            type: EventType.RUN_FINISHED,
            threadId: input.threadId,
            runId: input.runId,
            outcome: { type: 'cancelled' },
          },
        ) as unknown as ReturnType<typeof originalRun>,
    );

    textarea.value = 'Cerere anulată';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    sendBtn.click();
    await settleAgentTurn(() => fixture.detectChanges());
    expect(el.textContent).not.toContain('Evaluare Fair-Price');

    vi.spyOn(coreAgent, 'run').mockImplementation(originalRun);

    textarea.value = '2 camere în Gheorgheni';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    sendBtn.click();
    await settleAgentTurn(() => fixture.detectChanges());

    expect(el.textContent).not.toContain('Evaluare Fair-Price');
    expect(
      el.querySelectorAll('.cnA2uiCard--recommendations .cnA2uiCard__item').length,
    ).toBeGreaterThanOrEqual(2);
  });

  it('AC-CN-06-8: executes end-to-end keyboard flow with left filters, izi question, mockup prompt, detail view, and zero console errors', async () => {
    const consoleErrorSpy = vi.spyOn(console, 'error').mockImplementation(() => undefined);

    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;

    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const filterForm = el.querySelector<HTMLFormElement>('form.cnFilterBar__row');
    if (!searchInput || !filterForm) {
      throw new Error('Expected left filter controls');
    }
    searchInput.value = 'Cluj';
    searchInput.dispatchEvent(new Event('input'));
    filterForm.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    el.querySelector<HTMLButtonElement>('.cnFilterBar__reset')?.click();
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    if (!textarea) {
      throw new Error('Expected assistant textarea');
    }

    textarea.value = 'Vreau să caut o locuință';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    textarea.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true }),
    );
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    const rentOption = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard__option'),
    ).find(btn => btn.textContent?.includes('De închiriat'));
    rentOption?.click();
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    textarea.value = 'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.';
    textarea.dispatchEvent(new Event('input'));
    fixture.detectChanges();
    textarea.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true }),
    );
    fixture.detectChanges();
    await settleAgentTurn(() => fixture.detectChanges());

    const recItem = el.querySelector<HTMLButtonElement>(
      '.cnA2uiCard--recommendations .cnA2uiCard__item',
    );
    expect(recItem).not.toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard').length).toBeGreaterThanOrEqual(2);

    recItem?.dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Enter', cancelable: true, bubbles: true }),
    );
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const detailHeading = el.querySelector<HTMLHeadingElement>('.cnPropertyDetail__title');
    expect(detailHeading).not.toBeNull();
    expect(document.activeElement).toBe(detailHeading);

    el.querySelector<HTMLButtonElement>('.cnPropertyDetail__topbar button')?.click();
    fixture.detectChanges();
    expect(el.querySelector('.cnPropertyDetail')).toBeNull();
    expect(el.querySelectorAll('.cnPropertyCard').length).toBeGreaterThanOrEqual(2);
    expect(consoleErrorSpy).not.toHaveBeenCalled();
  });

  it('filters listings by city in the search bar and handles reference photo uploads with typing indicator in the assistant', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const searchInput = el.querySelector<HTMLInputElement>('#cn-search-input');
    const filterForm = el.querySelector<HTMLFormElement>('form.cnFilterBar__row');
    if (!searchInput || !filterForm) {
      throw new Error('Expected filter bar controls');
    }

    searchInput.value = 'București';
    searchInput.dispatchEvent(new Event('input'));
    filterForm.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const bucharestCards = Array.from(el.querySelectorAll('.cnPropertyCard__meta'));
    expect(bucharestCards.length).toBeGreaterThanOrEqual(3);
    expect(bucharestCards.every(node => node.textContent?.includes('București'))).toBe(true);

    const originalFileReader = globalThis.FileReader;
    class MockFileReader {
      public result: string | ArrayBuffer | null = null;
      public onload: (() => void) | null = null;

      public readAsDataURL(): void {
        this.result = 'data:image/jpeg;base64,REF_PHOTO';
        this.onload?.();
      }
    }
    vi.stubGlobal('FileReader', MockFileReader);

    try {
      const fileInput = el.querySelector<HTMLInputElement>('.cnAssistantDock input[type="file"]');
      const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
      const file = new File(['img'], 'apartament-modern-scandinav.jpg', { type: 'image/jpeg' });
      Object.defineProperty(fileInput, 'files', { value: [file], configurable: true });
      fileInput?.dispatchEvent(new Event('change'));
      fixture.detectChanges();

      sendBtn?.click();
      fixture.detectChanges();

      expect(el.querySelector('.cnAssistantDock__typing')).not.toBeNull();
      expect(el.querySelectorAll('.cnAssistantDock__dot').length).toBe(3);

      await settleAgentTurn(() => fixture.detectChanges());

      expect(el.querySelector('.cnAssistantDock__typing')).toBeNull();
      expect(el.querySelector('.cnAssistantDock__preview')).not.toBeNull();
      expect(
        el.querySelectorAll('.cnA2uiCard--recommendations .cnA2uiCard__item').length,
      ).toBeGreaterThanOrEqual(1);
    } finally {
      vi.stubGlobal('FileReader', originalFileReader);
    }
  });
});
