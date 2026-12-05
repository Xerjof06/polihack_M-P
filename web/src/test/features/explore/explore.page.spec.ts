import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { HttpAgent } from '@ag-ui/client';
import { provideCopilotKit } from '@copilotkit/angular';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { CnExplorePage } from '@App/features/explore/pages/explore/explore.page';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';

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
    images: ['https://images.unsplash.com/photo-1522708323590-d24dbb6b0267'],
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

  it('loads neighborhoods, properties, and renders the 70/30 workspace with docked assistant', async () => {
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
    expect(el.querySelector('.cnPropertyCard__vibe')?.textContent).toContain('95%');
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
