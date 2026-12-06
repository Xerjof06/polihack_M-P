import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import {
  AbstractAgent,
  type BaseEvent,
  type CustomEvent,
  EventType,
  type RunAgentInput,
  type StateSnapshotEvent,
  type TextMessageContentEvent,
  enforceEvents,
  verifyEvents,
} from '@ag-ui/client';
import { CopilotKit, provideCopilotKit } from '@copilotkit/angular';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import type { CoreModels } from '@Core/models';
import {
  CnBaseMockAgUiAgent,
  MOCK_AGENT_STEP_DELAY_MS,
} from '@Core/services/mocks/base-mock-ag-ui.agent';
import { CnMockAgUiAgent } from '@Core/services/mocks/mock-ag-ui.agent';
import { AGENT_ERROR_TRIGGER } from '@Core/services/mocks/preference-parser.helper';

function createRunInput(
  userMessage: string,
  state?: Partial<CoreModels.CozyNestSharedState>,
  forwardedProps?: Record<string, unknown>,
): RunAgentInput {
  return {
    threadId: 'thread-cn-04',
    runId: 'run-cn-04',
    state: state ?? {},
    forwardedProps,
    messages: [
      {
        id: 'user-msg-1',
        role: 'user',
        content: userMessage,
      },
    ],
    tools: [],
    context: [],
  };
}

function extractA2UiPayloads(events: readonly BaseEvent[]): CoreModels.A2UiPayload[] {
  return events
    .filter(
      (event): event is CustomEvent => event.type === EventType.CUSTOM && event['name'] === 'a2ui',
    )
    .map(event => event['value'] as CoreModels.A2UiPayload);
}

describe('CnMockAgUiAgent', () => {
  let agent: CnMockAgUiAgent;

  beforeEach(() => {
    vi.useFakeTimers();
    agent = new CnMockAgUiAgent({ agentId: 'default' });
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  async function collectStream(
    userMessage: string,
    state?: Partial<CoreModels.CozyNestSharedState>,
    forwardedProps?: Record<string, unknown>,
  ): Promise<{
    readonly events: BaseEvent[];
    readonly completed: boolean;
    readonly error: unknown;
  }> {
    const warnSpy = vi.spyOn(console, 'warn').mockImplementation(() => undefined);
    const events: BaseEvent[] = [];
    let completed = false;
    let error: unknown = null;

    agent
      .run(createRunInput(userMessage, state, forwardedProps))
      .pipe(enforceEvents(), verifyEvents())
      .subscribe({
        next: event => events.push(event),
        error: (err: unknown) => {
          error = err;
        },
        complete: () => {
          completed = true;
        },
      });

    expect(events.map(e => e.type)).toEqual([EventType.RUN_STARTED, EventType.STEP_STARTED]);
    expect(completed).toBe(false);

    await vi.advanceTimersByTimeAsync(MOCK_AGENT_STEP_DELAY_MS);
    expect(warnSpy).not.toHaveBeenCalled();

    return { events, completed, error };
  }

  it('AC-CN-04-1: supports RecommendedPropertiesCard and PreferenceQuestionCard in CoreModels.A2UiPayload', () => {
    const recCard: CoreModels.A2UiPayload = {
      type: 'RecommendedPropertiesCard',
      heading: 'Recomandări în Gheorgheni',
      items: [
        {
          id: 'prop-cj-32',
          title: 'Apartament 2 camere, Str. Albini',
          neighborhoodName: 'Gheorgheni',
          sqm: 50,
          floor: 2,
          highlight: 'Centrală proprie • Mobilat modern',
          price: 620,
          mode: 'rent',
          imageUrl: '/images/properties/prop-cj-32.jpg',
        },
      ],
    };

    const questionCard: CoreModels.A2UiPayload = {
      type: 'PreferenceQuestionCard',
      questionId: 'transaction-mode',
      question: 'Cauți de închiriat sau de cumpărat?',
      options: [{ id: 'opt-rent', label: 'De închiriat', prompt: 'Caut apartament de închiriat' }],
    };

    expect(recCard.type).toBe('RecommendedPropertiesCard');
    expect(questionCard.type).toBe('PreferenceQuestionCard');
  });

  it('AC-CN-04-2: extends AbstractAgent and runs inside provideCopilotKit with zero HTTP calls', async () => {
    expect(agent).toBeInstanceOf(CnBaseMockAgUiAgent);
    expect(agent).toBeInstanceOf(AbstractAgent);
    expect(agent.clone()).toBeInstanceOf(CnMockAgUiAgent);

    await TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideCopilotKit({
          selfManagedAgents: {
            default: new CnMockAgUiAgent({ agentId: 'default' }),
          },
          enableInspector: false,
        }),
      ],
    }).compileComponents();

    const httpTesting = TestBed.inject(HttpTestingController);
    const copilotKit = TestBed.inject(CopilotKit);
    const registeredAgent = copilotKit.core.getAgent('default');

    expect(registeredAgent).toBeInstanceOf(CnMockAgUiAgent);

    if (!registeredAgent) {
      throw new Error('Expected default CopilotKit agent to be registered');
    }

    registeredAgent.addMessage({
      id: 'user-cpk-1',
      role: 'user',
      content: 'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.',
    });

    const runPromise = copilotKit.core.runAgent({ agent: registeredAgent });
    await vi.advanceTimersByTimeAsync(MOCK_AGENT_STEP_DELAY_MS);
    await runPromise;

    expect(
      registeredAgent.messages.some(
        msg => msg.role === 'assistant' && typeof msg.content === 'string',
      ),
    ).toBe(true);
    httpTesting.verify();
  });

  it('AC-CN-04-3: emits valid AG-UI sequence with PreferenceQuestionCard for a broad prompt', async () => {
    const { events, completed, error } = await collectStream('Vreau să caut o locuință');

    expect(error).toBeNull();
    expect(completed).toBe(true);
    expect(events.map(e => e.type)).toEqual([
      EventType.RUN_STARTED,
      EventType.STEP_STARTED,
      EventType.CUSTOM,
      EventType.TEXT_MESSAGE_START,
      EventType.TEXT_MESSAGE_CONTENT,
      EventType.TEXT_MESSAGE_END,
      EventType.STEP_FINISHED,
      EventType.RUN_FINISHED,
    ]);

    const payloads = extractA2UiPayloads(events);
    expect(payloads).toHaveLength(1);
    const questionCard = payloads[0];
    expect(questionCard?.type).toBe('PreferenceQuestionCard');
    if (questionCard?.type === 'PreferenceQuestionCard') {
      expect(questionCard.question).toBe('Cauți de închiriat sau de cumpărat?');
      expect(questionCard.options.length).toBeGreaterThanOrEqual(2);
    }
  });

  it('AC-CN-04-4: emits STATE_SNAPSHOT, RecommendedPropertiesCard, and QuickChips for mockup and diacritic-free prompts', async () => {
    const mockupResult = await collectStream(
      'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.',
    );

    expect(mockupResult.error).toBeNull();
    expect(mockupResult.completed).toBe(true);

    const snapshotEvent = mockupResult.events.find(
      (event): event is StateSnapshotEvent => event.type === EventType.STATE_SNAPSHOT,
    );
    expect(snapshotEvent).toBeDefined();

    const snapshot = snapshotEvent?.snapshot as Partial<CoreModels.CozyNestSharedState>;
    expect(snapshot.mode).toBe('rent');
    expect(snapshot.filters?.neighborhoodId).toBe('gheorgheni');
    expect(snapshot.filters?.rooms).toBe(2);
    expect(snapshot.listings?.length).toBeGreaterThanOrEqual(2);
    expect(snapshot.listings?.every(item => item.neighborhoodId === 'gheorgheni')).toBe(true);

    const payloads = extractA2UiPayloads(mockupResult.events);
    const recCard = payloads.find(
      (p): p is CoreModels.RecommendedPropertiesCard => p.type === 'RecommendedPropertiesCard',
    );
    const quickChips = payloads.find(
      (p): p is Extract<CoreModels.A2UiPayload, { type: 'QuickChips' }> => p.type === 'QuickChips',
    );

    expect(recCard).toBeDefined();
    expect(recCard?.items.length).toBeGreaterThanOrEqual(2);
    expect(recCard?.items.length).toBeLessThanOrEqual(3);
    expect(recCard?.items.some(item => item.title.includes('Str. Albini'))).toBe(true);
    expect(recCard?.items.some(item => item.title.includes('Str. Unirii'))).toBe(true);
    expect(quickChips?.chips.length).toBeGreaterThanOrEqual(3);

    const studioResult = await collectStream('garsoniera zorilor sub 450 euro');
    const studioSnapshot = studioResult.events.find(
      (event): event is StateSnapshotEvent => event.type === EventType.STATE_SNAPSHOT,
    )?.snapshot as Partial<CoreModels.CozyNestSharedState>;

    expect(studioSnapshot.listings?.length).toBe(1);
    expect(studioSnapshot.listings?.[0]?.title).toBe('Garsonieră, Str. Observatorului');
  });

  it('AC-CN-04-6: never emits RecommendedPropertiesCard and emits filter-relaxation QuickChips on zero matches', async () => {
    const { events, completed, error } = await collectStream(
      'Vreau casă cu 10 camere sub 100 euro',
    );

    expect(error).toBeNull();
    expect(completed).toBe(true);

    const snapshotEvent = events.find(
      (event): event is StateSnapshotEvent => event.type === EventType.STATE_SNAPSHOT,
    );
    const snapshot = snapshotEvent?.snapshot as Partial<CoreModels.CozyNestSharedState>;
    expect(snapshot.listings).toEqual([]);

    const payloads = extractA2UiPayloads(events);
    expect(payloads.some(p => p.type === 'RecommendedPropertiesCard')).toBe(false);

    const quickChips = payloads.find(
      (p): p is Extract<CoreModels.A2UiPayload, { type: 'QuickChips' }> => p.type === 'QuickChips',
    );
    expect(quickChips?.chips.map(c => c.label)).toEqual([
      'Mărește bugetul',
      'Caută în toate cartierele',
      'Resetează preferințele',
    ]);

    const textEvent = events.find(
      (event): event is TextMessageContentEvent => event.type === EventType.TEXT_MESSAGE_CONTENT,
    );
    expect(textEvent?.delta).toContain('Nu am găsit');
  });

  it('AC-CN-04-7: emits PropertyComparator and FairPriceCard on follow-up prompts without viewing scheduling chips', async () => {
    const compareResult = await collectStream('Compară opțiunile', {
      comparisonIds: ['prop-cj-32', 'prop-cj-33'],
    });
    const comparePayloads = extractA2UiPayloads(compareResult.events);
    expect(comparePayloads.some(p => p.type === 'PropertyComparator')).toBe(true);
    const compareChips = comparePayloads.find(
      (p): p is Extract<CoreModels.A2UiPayload, { type: 'QuickChips' }> => p.type === 'QuickChips',
    );
    expect(compareChips?.chips.some(c => c.label.toLowerCase().includes('vizionar'))).toBe(false);

    const fairPriceResult = await collectStream('Care este prețul corect?', {
      selectedPropertyId: 'prop-cj-32',
    });
    const fairPricePayloads = extractA2UiPayloads(fairPriceResult.events);
    expect(fairPricePayloads.some(p => p.type === 'FairPriceCard')).toBe(true);
    const priceChips = fairPricePayloads.find(
      (p): p is Extract<CoreModels.A2UiPayload, { type: 'QuickChips' }> => p.type === 'QuickChips',
    );
    expect(priceChips?.chips.some(c => c.label.toLowerCase().includes('vizionar'))).toBe(false);
  });

  it('AC-CN-04-8: fails stream cleanly on __agent_error__ without throwing synchronously', async () => {
    const { events, completed, error } = await collectStream(AGENT_ERROR_TRIGGER);

    expect(completed).toBe(false);
    expect(error).toBeInstanceOf(Error);
    expect(events.map(e => e.type)).toEqual([
      EventType.RUN_STARTED,
      EventType.STEP_STARTED,
      EventType.STEP_FINISHED,
      EventType.RUN_ERROR,
    ]);

    const onRunFailed = vi.fn();
    agent.addMessage({ id: 'err-u1', role: 'user', content: AGENT_ERROR_TRIGGER });
    const runPromise = agent.runAgent(undefined, { onRunFailed }).catch((err: unknown) => err);
    await vi.advanceTimersByTimeAsync(MOCK_AGENT_STEP_DELAY_MS);
    const handled = await runPromise;

    expect(handled).toBeInstanceOf(Error);
    expect(onRunFailed).toHaveBeenCalledTimes(1);
  });

  it('uses uploaded reference images and multi-city prompts to return visually matched recommendations', async () => {
    const imageResult = await collectStream(
      'Caut ceva similar în Brașov',
      {},
      {
        inspirationImage: 'data:image/jpeg;base64,DEMO',
        inspirationVibeHints: ['scandinavian', 'bright', 'cozy'],
        inspirationFileName: 'living-nordic.jpg',
      },
    );

    expect(imageResult.error).toBeNull();
    expect(imageResult.completed).toBe(true);

    const payloads = extractA2UiPayloads(imageResult.events);
    const recCard = payloads.find(
      (p): p is CoreModels.RecommendedPropertiesCard => p.type === 'RecommendedPropertiesCard',
    );
    expect(recCard?.heading).toBe('Locuințe similare cu poza de referință');
    expect(recCard?.items.length).toBeGreaterThanOrEqual(1);
    expect(recCard?.items.some(item => item.neighborhoodName === 'Tractorul')).toBe(true);

    const textEvent = imageResult.events.find(
      (event): event is TextMessageContentEvent => event.type === EventType.TEXT_MESSAGE_CONTENT,
    );
    expect(textEvent?.delta).toContain('living-nordic.jpg');

    const cityResult = await collectStream('Caut apartament de închiriat în București');
    const citySnapshot = cityResult.events.find(
      (event): event is StateSnapshotEvent => event.type === EventType.STATE_SNAPSHOT,
    )?.snapshot as Partial<CoreModels.CozyNestSharedState>;
    expect(citySnapshot.listings?.length).toBeGreaterThanOrEqual(1);
    expect(citySnapshot.listings?.every(item => item.address.includes('București'))).toBe(true);

    const fiveResult = await collectStream('Arată-mi 5 apartamente de închiriat în Cluj');
    const fiveRecCard = extractA2UiPayloads(fiveResult.events).find(
      (p): p is CoreModels.RecommendedPropertiesCard => p.type === 'RecommendedPropertiesCard',
    );
    expect(fiveRecCard?.items).toHaveLength(5);

    const oneResult = await collectStream('Dă-mi 1 apartament în Gheorgheni');
    const oneRecCard = extractA2UiPayloads(oneResult.events).find(
      (p): p is CoreModels.RecommendedPropertiesCard => p.type === 'RecommendedPropertiesCard',
    );
    expect(oneRecCard?.items).toHaveLength(1);
  });
});
