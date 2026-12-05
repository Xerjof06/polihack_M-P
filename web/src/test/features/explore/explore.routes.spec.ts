import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { HttpAgent } from '@ag-ui/client';
import { provideCopilotKit } from '@copilotkit/angular';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { ROUTES } from '@App/app.routes';
import { EXPLORE_ROUTES } from '@App/features/explore/explore.routes';
import { CnExplorePage } from '@App/features/explore/pages/explore/explore.page';
import { CnMockPropertiesApiService } from '@App/features/explore/services/mock-properties-api.service';
import { CnWorkspaceStateService } from '@App/features/explore/services/workspace-state.service';
import { environment } from '@Core/config/environment';
import { CoreConstants } from '@Core/constants';
import { CnHealthApiService } from '@Core/services/health-api.service';
import { CnBaseMockApiService } from '@Core/services/mocks/base-mock-api.service';
import { CnMockHealthApiService } from '@Core/services/mocks/mock-health-api.service';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';

describe('Explore Routes API Providers', () => {
  let httpTesting: HttpTestingController;

  beforeEach(async () => {
    vi.useFakeTimers();
    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(ROUTES),
        { provide: CnHealthApiService, useClass: CnMockHealthApiService },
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
    vi.useRealTimers();
  });

  it('loads neighborhoods and listings from the real backend API when useMocks is false', async () => {
    const healthApi = TestBed.inject(CnHealthApiService);
    expect(healthApi).toBeInstanceOf(CnMockHealthApiService);
    expect(healthApi).toBeInstanceOf(CnBaseMockApiService);

    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/');

    const neighborhoodsReq = httpTesting.expectOne(CoreConstants.API_ENDPOINTS.Neighborhoods);
    neighborhoodsReq.flush([
      {
        id: 'gheorgheni',
        name: 'Gheorgheni',
        city: 'Cluj-Napoca',
        avgRentPerSqm: 11.5,
        avgBuyPerSqm: 2750,
        developmentPotentialScore: 8,
        quietnessScore: 8,
        transitScore: 9,
        upcomingProjects: ['Parcul Est'],
      },
    ]);

    const propertiesReq = httpTesting.expectOne(req =>
      req.url.startsWith(CoreConstants.API_ENDPOINTS.Properties),
    );
    propertiesReq.flush([
      {
        id: 'prop-cj-01',
        title: 'Apartament 2 camere, Str. Albini',
        mode: 'rent',
        price: 620,
        sqm: 52,
        rooms: 2,
        floor: 2,
        totalFloors: 5,
        hasElevator: true,
        buildYear: 2020,
        neighborhoodId: 'gheorgheni',
        neighborhoodName: 'Gheorgheni',
        address: 'Str. Albini 10',
        lat: 46.77,
        lng: 23.62,
        heatingType: 'central_own',
        insulated: true,
        petFriendly: true,
        workFromHomeReady: true,
        naturalLightScore: 9,
        cozyScore: 9,
        vibeTags: ['cozy', 'modern'],
        images: ['/images/properties/prop-cj-01.jpg'],
        description: 'Apartament luminos',
        redFlags: [],
        ownerContact: 'Ana',
        vibeMatchPercent: 95,
        fairPriceVerdict: 'fair',
        deltaPercent: -2.1,
      },
    ]);

    harness.detectChanges();

    const el = harness.routeNativeElement as HTMLElement;
    const exploreDebugEl = harness.fixture.debugElement.query(By.directive(CnExplorePage));
    const state = exploreDebugEl?.injector.get(CnWorkspaceStateService);
    expect(el.querySelectorAll('.cnPropertyCard').length).toBe(1);
    expect(state?.neighborhoods().length).toBe(1);
    expect(el.querySelector('cn-notice')).toBeNull();
  });

  it('respects environment.useMocks on EXPLORE_ROUTES and uses real CnPropertiesApiService by default', () => {
    const exploreRoute = EXPLORE_ROUTES[0];
    const routeProviders = exploreRoute?.providers ?? [];

    if (environment.useMocks) {
      expect(routeProviders).toContainEqual({
        provide: CnPropertiesApiService,
        useClass: CnMockPropertiesApiService,
      });
    } else {
      expect(routeProviders).toHaveLength(0);
    }

    const rootPropertiesApi = TestBed.inject(CnPropertiesApiService);
    expect(rootPropertiesApi).toBeInstanceOf(CnPropertiesApiService);
    expect(rootPropertiesApi).not.toBeInstanceOf(CnMockPropertiesApiService);
  });
});
