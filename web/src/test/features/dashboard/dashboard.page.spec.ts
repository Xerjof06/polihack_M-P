import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { BmwDashboardPage } from '@App/features/dashboard/pages/dashboard/dashboard.page';
import { CoreConstants } from '@Core/constants';
import { BmwDataModeService } from '@Core/services/data-mode.service';
import sampleResponse from '@Public/mocks/sample-response.json';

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

  it('loads KPI stat cards and renders the 2-column diagnosis panel in mock mode', async () => {
    const fixture = TestBed.createComponent(BmwDashboardPage);
    fixture.detectChanges();

    const mockReq = httpTesting.expectOne(CoreConstants.SAMPLE_MOCK_URL);
    mockReq.flush(sampleResponse);

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('bmw-stat').length).toBe(3);
    expect(el.querySelector('.bmwDiagnosis__grid')).not.toBeNull();
    expect(el.querySelector('.bmwTicket__id')?.textContent).toContain('BMW-CD-2026-0726-X3');
  });

  it('calls live backend endpoint when mock mode is toggled off', async () => {
    const dataMode = TestBed.inject(BmwDataModeService);
    dataMode.toggleMode();

    const fixture = TestBed.createComponent(BmwDashboardPage);
    fixture.detectChanges();

    const liveReq = httpTesting.expectOne({
      method: 'POST',
      url: CoreConstants.API_ENDPOINTS.Analyze,
    });
    liveReq.flush(sampleResponse);

    await fixture.whenStable();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('bmw-diagnosis-panel')).not.toBeNull();
  });
});
