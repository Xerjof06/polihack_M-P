import {
  AbstractAgent,
  type AgentConfig,
  type BaseEvent,
  EventType,
  type RunAgentInput,
  contentToText,
} from '@ag-ui/client';
import { Observable, concat, defer, of, throwError, timer } from 'rxjs';
import { mergeMap } from 'rxjs/operators';
import type { CoreModels } from '@Core/models';

export const MOCK_AGENT_STEP_DELAY_MS = 750;

export type AgUiEventStream = ReturnType<AbstractAgent['run']>;

export interface MockAgUiAgentConfig extends AgentConfig {
  readonly stepDelayMs?: number;
}

export type MockAgentTurnPlan =
  | {
      readonly kind: 'success';
      readonly stateSnapshot?: Partial<CoreModels.CozyNestSharedState>;
      readonly a2uiPayloads: readonly CoreModels.A2UiPayload[];
      readonly assistantText: string;
    }
  | {
      readonly kind: 'error';
      readonly message: string;
      readonly code: string;
    };

export abstract class CnBaseMockAgUiAgent extends AbstractAgent {
  protected readonly stepDelayMs: number;

  protected constructor(config: MockAgUiAgentConfig = {}) {
    super(config);
    this.stepDelayMs = config.stepDelayMs ?? MOCK_AGENT_STEP_DELAY_MS;
  }

  public override run(input: RunAgentInput): AgUiEventStream {
    return defer(() => {
      const stepName = this.resolveStepName(input);
      const plan = this.buildTurnPlan(input);

      const openingEvents: BaseEvent[] = [
        {
          type: EventType.RUN_STARTED,
          threadId: input.threadId,
          runId: input.runId,
        },
        {
          type: EventType.STEP_STARTED,
          stepName,
        },
      ];

      const delayedEvents$ = timer(this.stepDelayMs).pipe(
        mergeMap(() => this.buildPostStepEvents(input, stepName, plan)),
      );

      return concat(of(...openingEvents), delayedEvents$);
    }) as unknown as AgUiEventStream;
  }

  public override clone(): this {
    return Object.assign(super.clone(), { stepDelayMs: this.stepDelayMs }) as this;
  }

  protected extractLatestUserText(input: RunAgentInput): string {
    const userMessages = input.messages.filter(message => message.role === 'user');
    const latest = userMessages[userMessages.length - 1];

    if (latest === undefined) {
      return '';
    }

    if (typeof latest.content === 'string') {
      return latest.content;
    }

    if (Array.isArray(latest.content)) {
      return contentToText(latest.content);
    }

    return '';
  }

  protected extractSharedState(input: RunAgentInput): Partial<CoreModels.CozyNestSharedState> {
    if (typeof input.state === 'object' && input.state !== null) {
      return input.state as Partial<CoreModels.CozyNestSharedState>;
    }

    return {};
  }

  protected extractForwardedProps(input: RunAgentInput): Record<string, unknown> {
    if (typeof input.forwardedProps === 'object' && input.forwardedProps !== null) {
      return input.forwardedProps as Record<string, unknown>;
    }

    return {};
  }

  protected createMessageId(runId: string): string {
    return `assistant-${runId}-${Date.now()}`;
  }

  protected abstract resolveStepName(input: RunAgentInput): string;

  protected abstract buildTurnPlan(input: RunAgentInput): MockAgentTurnPlan;

  private buildPostStepEvents(
    input: RunAgentInput,
    stepName: string,
    plan: MockAgentTurnPlan,
  ): Observable<BaseEvent> {
    if (plan.kind === 'error') {
      const failureEvents: BaseEvent[] = [
        {
          type: EventType.STEP_FINISHED,
          stepName,
        },
        {
          type: EventType.RUN_ERROR,
          message: plan.message,
          code: plan.code,
        },
      ];

      return concat(
        of(...failureEvents),
        throwError(() => new Error(plan.message)),
      );
    }

    const events: BaseEvent[] = [];

    if (plan.stateSnapshot !== undefined) {
      events.push({
        type: EventType.STATE_SNAPSHOT,
        snapshot: plan.stateSnapshot,
      });
    }

    for (const payload of plan.a2uiPayloads) {
      events.push({
        type: EventType.CUSTOM,
        name: 'a2ui',
        value: payload,
      });
    }

    const messageId = this.createMessageId(input.runId);
    events.push(
      {
        type: EventType.TEXT_MESSAGE_START,
        messageId,
        role: 'assistant',
      },
      {
        type: EventType.TEXT_MESSAGE_CONTENT,
        messageId,
        delta: plan.assistantText,
      },
      {
        type: EventType.TEXT_MESSAGE_END,
        messageId,
      },
      {
        type: EventType.STEP_FINISHED,
        stepName,
      },
      {
        type: EventType.RUN_FINISHED,
        threadId: input.threadId,
        runId: input.runId,
      },
    );

    return of(...events);
  }
}
