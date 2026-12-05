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
import { CnMockViewingsApiService } from '@App/features/explore/services/mock-viewings-api.service';
import { CnWorkspaceStateService } from '@App/features/explore/services/workspace-state.service';
import { CoreConstants } from '@Core/constants';
import { CnHealthApiService } from '@Core/services/health-api.service';
import { CnBaseMockApiService, MOCK_LATENCY_MS } from '@Core/services/mocks/base-mock-api.service';
import { CnMockHealthApiService } from '@Core/services/mocks/mock-health-api.service';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';
import { CnViewingsApiService } from '@Core/services/viewings-api.service';

describe('Explore Routes Mock Providers', () => {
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

  it('AC-CN-01-1: loads neighborhoods and mock listings on the explore route with zero HTTP requests', async () => {
    const healthApi = TestBed.inject(CnHealthApiService);
    expect(healthApi).toBeInstanceOf(CnMockHealthApiService);
    expect(healthApi).toBeInstanceOf(CnBaseMockApiService);

    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/');

    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    harness.detectChanges();

    const el = harness.routeNativeElement as HTMLElement;
    const exploreDebugEl = harness.fixture.debugElement.query(By.directive(CnExplorePage));
    const state = exploreDebugEl?.injector.get(CnWorkspaceStateService);
    expect(el.querySelectorAll('.cnPropertyCard').length).toBeGreaterThanOrEqual(12);
    expect(state?.neighborhoods().length).toBeGreaterThanOrEqual(7);
    expect(el.querySelector('cn-notice')).toBeNull();
  });

  it('AC-CN-01-10: configures mock providers on EXPLORE_ROUTES while keeping root real API services intact', () => {
    const exploreRoute = EXPLORE_ROUTES[0];
    expect(exploreRoute?.providers).toBeDefined();

    const routeProviders = exploreRoute?.providers ?? [];
    expect(routeProviders).toContainEqual({
      provide: CnPropertiesApiService,
      useClass: CnMockPropertiesApiService,
    });
    expect(routeProviders).toContainEqual({
      provide: CnViewingsApiService,
      useClass: CnMockViewingsApiService,
    });

    const rootPropertiesApi = TestBed.inject(CnPropertiesApiService);
    const rootViewingsApi = TestBed.inject(CnViewingsApiService);
    expect(rootPropertiesApi).toBeInstanceOf(CnPropertiesApiService);
    expect(rootPropertiesApi).not.toBeInstanceOf(CnMockPropertiesApiService);
    expect(rootViewingsApi).toBeInstanceOf(CnViewingsApiService);
    expect(rootViewingsApi).not.toBeInstanceOf(CnMockViewingsApiService);
  });
});
