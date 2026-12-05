import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  effect,
  input,
  output,
  viewChild,
} from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { CnBaseAssistantView } from '@App/features/explore/pages/explore/views/base-assistant.view';
import { AssistantChatEntry } from '@App/features/explore/services/workspace-state.service';
import type { CoreModels } from '@Core/models';
import { CnFocusFirstInvalidDirective } from '@Shared/directives/focus-first-invalid.directive';
import { CnButtonComponent } from '@Ui/index';

export interface InspirationPhotoUpload {
  readonly imageDataUrl: string;
  readonly vibeHints: readonly string[];
  readonly fileName: string;
}

export interface ViewingApprovalSubmission {
  readonly propertyId: string;
  readonly proposedDateTime: string;
  readonly proposedPrice: number | null;
  readonly messageToOwner: string;
}

@Component({
  selector: 'cn-assistant-dock-view',
  imports: [ReactiveFormsModule, CnButtonComponent, CnFocusFirstInvalidDirective],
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
  public readonly pendingDraft = input<CoreModels.ViewingBookingDraft | null>(null);
  public readonly viewingBusy = input<boolean>(false);

  public readonly sendPrompt = output<string>();
  public readonly uploadInspiration = output<InspirationPhotoUpload>();
  public readonly approveViewing = output<ViewingApprovalSubmission>();
  public readonly cancelViewing = output<void>();
  public readonly resetChat = output<void>();
  public readonly collapse = output<void>();
  public readonly focusProperty = output<string>();

  private readonly _messagesContainer = viewChild<ElementRef<HTMLDivElement>>('messagesContainer');
  private readonly _composerInput = viewChild<ElementRef<HTMLTextAreaElement>>('composerInput');

  protected readonly viewingForm = new FormGroup({
    proposedDateTime: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    proposedPrice: new FormControl<string>('', { nonNullable: true }),
    messageToOwner: new FormControl<string>('', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(5), Validators.maxLength(1000)],
    }),
  });

  public constructor() {
    super();

    effect(() => {
      const draft = this.pendingDraft();

      if (draft === null) {
        return;
      }

      const localIso = this.toLocalDateTimeInput(draft.proposedDateTime);
      this.viewingForm.patchValue({
        proposedDateTime: localIso,
        proposedPrice: draft.suggestedPrice !== null ? String(draft.suggestedPrice) : '',
        messageToOwner: draft.messageToOwner,
      });
    });

    effect(() => {
      const messageCount = this.messages().length;
      const running = this.isRunning();
      const hasDraft = this.pendingDraft() !== null;
      const container = this._messagesContainer()?.nativeElement;

      if (messageCount <= 1) {
        this.resetAnsweredQuestions();
      }

      if (container !== undefined && (messageCount > 0 || running || hasDraft)) {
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

  protected override emitReset(): void {
    this.resetChat.emit();
  }

  protected override emitFocusProperty(propertyId: string): void {
    this.focusProperty.emit(propertyId);
  }

  protected onResetChat(): void {
    this.resetConversation(this._composerInput()?.nativeElement);
  }

  protected submitViewingApproval(): void {
    const draft = this.pendingDraft();

    if (draft === null || this.viewingForm.invalid) {
      this.viewingForm.markAllAsTouched();

      return;
    }

    const raw = this.viewingForm.getRawValue();
    const numericPrice = Number(raw.proposedPrice);
    const proposedPrice =
      raw.proposedPrice.trim().length > 0 && Number.isFinite(numericPrice) && numericPrice > 0
        ? numericPrice
        : null;

    const isoDate = new Date(raw.proposedDateTime).toISOString();

    this.approveViewing.emit({
      propertyId: draft.propertyId,
      proposedDateTime: isoDate,
      proposedPrice,
      messageToOwner: raw.messageToOwner.trim(),
    });
  }

  private toLocalDateTimeInput(isoString: string): string {
    const parsed = new Date(isoString);

    if (Number.isNaN(parsed.getTime())) {
      const tomorrow = new Date(Date.now() + 86_400_000);

      return tomorrow.toISOString().slice(0, 16);
    }

    const offsetMinutes = parsed.getTimezoneOffset();
    const local = new Date(parsed.getTime() - offsetMinutes * 60_000);

    return local.toISOString().slice(0, 16);
  }
}
