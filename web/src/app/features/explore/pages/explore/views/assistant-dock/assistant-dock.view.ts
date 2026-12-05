import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  input,
  output,
  viewChild,
} from '@angular/core';
import {
  CnBaseAssistantView,
  type ReferencePhotoSubmission,
} from '@App/features/explore/pages/explore/views/base-assistant.view';
import { AssistantChatEntry } from '@App/features/explore/services/workspace-state.service';
import type { CoreModels } from '@Core/models';

export interface InspirationPhotoUpload {
  readonly imageDataUrl: string;
  readonly vibeHints: readonly string[];
  readonly fileName: string;
  readonly customPrompt?: string;
}

@Component({
  selector: 'cn-assistant-dock-view',
  imports: [],
  templateUrl: './assistant-dock.view.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    class: 'cnAssistantDock',
  },
})
export class CnAssistantDockView extends CnBaseAssistantView {
  public readonly messages = input.required<readonly AssistantChatEntry[]>();
  public readonly quickChips = input.required<readonly CoreModels.QuickChip[]>();
  public readonly isRunning = input.required<boolean>();
  public readonly activeStep = input<string | null>(null);

  public readonly sendPrompt = output<string>();
  public readonly uploadInspiration = output<InspirationPhotoUpload>();
  public readonly resetChat = output<void>();
  public readonly collapse = output<void>();
  public readonly focusProperty = output<string>();

  private readonly _messagesContainer = viewChild<ElementRef<HTMLDivElement>>('messagesContainer');
  private readonly _composerInput = viewChild<ElementRef<HTMLTextAreaElement>>('composerInput');

  public constructor() {
    super();

    effect(() => {
      const messageCount = this.messages().length;
      const running = this.isRunning();
      const container = this._messagesContainer()?.nativeElement;

      if (messageCount <= 1) {
        this.resetAnsweredQuestions();
      }

      if (container !== undefined && (messageCount > 0 || running)) {
        this.scrollContainerToBottom(container);
      }
    });
  }

  protected override isBusy(): boolean {
    return this.isRunning();
  }

  protected override emitPrompt(prompt: string): void {
    this.sendPrompt.emit(prompt);
  }

  protected override emitUploadReference(submission: ReferencePhotoSubmission): void {
    this.uploadInspiration.emit(submission);
  }

  protected override emitReset(): void {
    this.resetChat.emit();
  }

  protected override emitFocusProperty(propertyId: string): void {
    this.focusProperty.emit(propertyId);
  }

  protected onResetChat(): void {
    this.resetConversation(this._composerInput()?.nativeElement);
  }

  protected onReferenceFileChange(event: Event): void {
    const target = event.target;

    if (target instanceof HTMLInputElement) {
      const file = target.files?.[0];

      if (file !== undefined) {
        this.attachReferenceFile(file);
      }

      target.value = '';
    }
  }
}
