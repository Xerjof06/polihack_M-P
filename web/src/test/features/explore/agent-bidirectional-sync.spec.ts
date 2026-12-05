import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { CopilotKit, provideCopilotKit } from '@copilotkit/angular';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CnExplorePage } from '@App/features/explore/pages/explore/explore.page';
import { CnPropertyGridView } from '@App/features/explore/pages/explore/views/property-grid/property-grid.view';
import { CnMockPropertiesApiService } from '@App/features/explore/services/mock-properties-api.service';
import type { CoreModels } from '@Core/models';
import { MOCK_LATENCY_MS } from '@Core/services/mocks/base-mock-api.service';
import { CnMockAgUiAgent } from '@Core/services/mocks/mock-ag-ui.agent';
import { CnPropertiesApiService } from '@Core/services/properties-api.service';

describe('CozyNest Bidirectional UI <-> Agent Sync', () => {
  let copilotKit: CopilotKit;
  let httpTesting: HttpTestingController;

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

    copilotKit = TestBed.inject(CopilotKit);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('UI -> Agent sync updates Signals and calls agent.setState on mode, rooms, favorite, and dismiss changes', async () => {
    const coreAgent = copilotKit.core.getAgent('default');
    if (!coreAgent) {
      throw new Error('Expected default agent');
    }

    const setStateSpy = vi.spyOn(coreAgent, 'setState');

    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;

    // 1. Mode switch to Închiriere
    const rentBtn = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnFilterBar__mode-btn'),
    ).find(btn => btn.textContent?.trim() === 'Închiriere');
    rentBtn?.click();
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    // 2. Favorite toggle & Dismiss via CnPropertyGridView outputs
    const gridView = fixture.debugElement.query(By.directive(CnPropertyGridView))
      .componentInstance as CnPropertyGridView;
    gridView.toggleFavorite.emit('prop-cj-01');
    fixture.detectChanges();

    gridView.dismissProperty.emit('prop-cj-09');
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    expect(setStateSpy).toHaveBeenCalled();
    const lastState = setStateSpy.mock.calls.at(-1)?.[0] as CoreModels.CozyNestSharedState;
    expect(lastState.mode).toBe('rent');
    expect(lastState.filters.mode).toBe('rent');
    expect(lastState.favoriteIds).toContain('prop-cj-01');
    expect(lastState.rejectedIds).toContain('prop-cj-09');
    expect(lastState.filters.excludeIds).toContain('prop-cj-09');
  });

  it('Agent -> UI sync executes updateFilters, focusProperty, and openComparisonView frontend tools cleanly', async () => {
    const fixture = TestBed.createComponent(CnExplorePage);
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const updateFiltersTool = copilotKit.core.getTool({ toolName: 'updateFilters' });
    const focusPropertyTool = copilotKit.core.getTool({ toolName: 'focusProperty' });
    const openCompareTool = copilotKit.core.getTool({ toolName: 'openComparisonView' });

    expect(updateFiltersTool).toBeDefined();
    expect(focusPropertyTool).toBeDefined();
    expect(openCompareTool).toBeDefined();

    // 1. Agent calls updateFilters -> left workspace stays unchanged (chat-only searches)
    const toolCtx = {} as never;
    const updateResult = await updateFiltersTool?.handler?.(
      { mode: 'rent', maxPrice: 700, neighborhoodId: 'gheorgheni', rooms: 2 },
      toolCtx,
    );
    expect(updateResult).toEqual({ updated: false, chatOnly: true });
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.cnFilterBar__mode-btn.is-active')?.textContent?.trim()).toBe('Toate');
    expect(el.querySelector<HTMLSelectElement>('#cn-rooms-select')?.value).toBe('');

    // 2. Agent calls focusProperty -> detail view opens
    const focusResult = await focusPropertyTool?.handler?.({ propertyId: 'prop-cj-01' }, toolCtx);
    expect(focusResult).toEqual({ focused: 'prop-cj-01' });
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();
    expect(el.querySelector('.cnPropertyDetail')).not.toBeNull();

    // 3. Agent calls openComparisonView -> comparison view opens
    const compareResult = await openCompareTool?.handler?.(
      { propertyIds: ['prop-cj-01', 'prop-cj-02'] },
      toolCtx,
    );
    expect(compareResult).toEqual({ opened: ['prop-cj-01', 'prop-cj-02'] });
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    fixture.detectChanges();
    expect(el.querySelector('.cnCompare')).not.toBeNull();
    httpTesting.verify();
  });
});
