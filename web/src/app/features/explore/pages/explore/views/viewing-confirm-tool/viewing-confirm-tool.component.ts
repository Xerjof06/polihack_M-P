import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import type { HumanInTheLoopToolCall, HumanInTheLoopToolRenderer } from '@copilotkit/angular';

export interface ViewingConfirmToolArgs extends Record<string, unknown> {
  readonly propertyId: string;
  readonly propertyTitle: string;
  readonly listingPrice: number;
  readonly suggestedPrice: number | null;
  readonly proposedDateTime: string;
  readonly messageToOwner: string;
}

@Component({
  selector: 'cn-viewing-confirm-tool',
  templateUrl: './viewing-confirm-tool.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnA2uiCard',
  },
})
export class CnViewingConfirmToolComponent implements HumanInTheLoopToolRenderer<ViewingConfirmToolArgs> {
  public readonly toolCall = input.required<HumanInTheLoopToolCall<ViewingConfirmToolArgs>>();

  protected approve(): void {
    this.toolCall().respond({ approved: true });
  }

  protected reject(): void {
    this.toolCall().respond({ approved: false });
  }
}
