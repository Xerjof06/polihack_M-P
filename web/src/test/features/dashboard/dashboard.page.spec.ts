import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { BmwDashboardPage } from '@App/features/dashboard/pages/dashboard/dashboard.page';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';

const ANALYSIS_FIXTURE: CoreModels.AiAnalysisResponse = {
  isFallback: false,
  summary:
    'Setarea Data Privacy din iDrive OS 9 blochează Remote 3D View și sincronizarea My Trips.',
  riskOrEfficiencyLevel: 'WARNING',
  recommendedActions: [
    {
      title: 'Activează Data Privacy din iDrive OS 9',
      description:
        'Deschide Apps -> System Settings -> Data Privacy și activează toate serviciile.',
      priority: 'HIGH',
    },
  ],
  mapPoints: [],
  mcpToolsExecuted: [],
  generatedTicket: {
    ticketId: 'BMW-CD-2026-0726-X3',
    vinModel: 'BMW X3 G45 (WBA55GP090N128491)',
    rootCauseCategory: 'iDrive OS 9 Data Privacy Consent Blocked',
    technicalPayload: '{}',
  },
};

describe('BmwDashboardPage', () => {
  let httpTesting: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BmwDashboardPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('loads KPI stat cards and renders diagnosis panel from the live API without technical debug blocks', async () => {
    const fixture = TestBed.createComponent(BmwDashboardPage);
    fixture.detectChanges();

    const liveReq = httpTesting.expectOne({
      method: 'POST',
      url: CoreConstants.API_ENDPOINTS.Analyze,
    });
    liveReq.flush(ANALYSIS_FIXTURE);

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('bmw-stat').length).toBe(3);
    expect(el.querySelector('.bmwDiagnosis__grid')).not.toBeNull();
    expect(el.querySelector('.bmwTicket__id')?.textContent).toContain('BMW-CD-2026-0726-X3');
    expect(el.querySelector('.bmwMcpTrace')).toBeNull();
    expect(el.querySelector('.bmwTicket__payload')).toBeNull();
  });

  it('renders an error notice when the backend request fails', async () => {
    const fixture = TestBed.createComponent(BmwDashboardPage);
    fixture.detectChanges();

    const liveReq = httpTesting.expectOne({
      method: 'POST',
      url: CoreConstants.API_ENDPOINTS.Analyze,
    });
    liveReq.flush(
      { detail: 'Backend indisponibil' },
      { status: 503, statusText: 'Service Unavailable' },
    );

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('bmw-notice')).not.toBeNull();
    expect(el.querySelector('bmw-diagnosis-panel')).toBeNull();
  });
});
