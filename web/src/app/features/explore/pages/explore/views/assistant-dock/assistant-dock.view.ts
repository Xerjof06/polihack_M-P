import {
  ChangeDetectionStrategy,
  Component,
  effect,
  inject,
  input,
  output,
  signal,
} from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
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
export class CnAssistantDockView {
  private readonly _fb = inject(FormBuilder);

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

  protected readonly promptText = signal<string>('');

  protected readonly viewingForm = this._fb.nonNullable.group({
    proposedDateTime: ['', Validators.required],
    proposedPrice: [''],
    messageToOwner: [
      '',
      [Validators.required, Validators.minLength(5), Validators.maxLength(1000)],
    ],
  });

  public constructor() {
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
  }

  protected onPromptInput(event: Event): void {
    const target = event.target;

    if (target instanceof HTMLTextAreaElement) {
      this.promptText.set(target.value);
    }
  }

  protected onComposerKeydown(event: KeyboardEvent): void {
    if (event.key === 'Enter' && !event.shiftKey) {
      event.preventDefault();
      this.submitPrompt();
    }
  }

  protected submitPrompt(): void {
    const trimmed = this.promptText().trim();

    if (trimmed.length === 0 || this.isRunning()) {
      return;
    }

    this.promptText.set('');
    this.sendPrompt.emit(trimmed);
  }

  protected onChipClick(chip: CoreModels.QuickChip): void {
    if (!this.isRunning()) {
      this.sendPrompt.emit(chip.prompt);
    }
  }

  protected onFileSelected(event: Event): void {
    const target = event.target;

    if (!(target instanceof HTMLInputElement) || !target.files || target.files.length === 0) {
      return;
    }

    const file = target.files[0];

    if (!file) {
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string') {
        void this.extractVibeAndEmit(reader.result, file.name);
      }
    };
    reader.readAsDataURL(file);
    target.value = '';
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

  private async extractVibeAndEmit(imageDataUrl: string, fileName: string): Promise<void> {
    const hints = await this.analyzeImageVibeHints(imageDataUrl, fileName);
    this.uploadInspiration.emit({
      imageDataUrl,
      vibeHints: hints,
      fileName,
    });
  }

  private analyzeImageVibeHints(dataUrl: string, fileName: string): Promise<readonly string[]> {
    return new Promise(resolve => {
      const img = new Image();
      img.onload = () => {
        try {
          const canvas = document.createElement('canvas');
          canvas.width = 24;
          canvas.height = 24;
          const ctx = canvas.getContext('2d');

          if (!ctx) {
            resolve(['cozy', 'scandinavian', 'bright']);

            return;
          }

          ctx.drawImage(img, 0, 0, 24, 24);
          const pixels = ctx.getImageData(0, 0, 24, 24).data;
          let rSum = 0;
          let gSum = 0;
          let bSum = 0;
          const count = pixels.length / 4;

          for (let i = 0; i < pixels.length; i += 4) {
            rSum += pixels[i] ?? 0;
            gSum += pixels[i + 1] ?? 0;
            bSum += pixels[i + 2] ?? 0;
          }

          const rAvg = rSum / count;
          const gAvg = gSum / count;
          const bAvg = bSum / count;
          const luminance = (0.299 * rAvg + 0.587 * gAvg + 0.114 * bAvg) / 255;

          const hints: string[] = ['cozy'];

          if (luminance >= 0.52) {
            hints.push('bright');
          }

          if (rAvg >= bAvg + 10) {
            hints.push('scandinavian');
          } else {
            hints.push('modern');
          }

          if (fileName.toLowerCase().includes('quiet')) {
            hints.push('quiet');
          }

          resolve(hints);
        } catch {
          resolve(['cozy', 'scandinavian', 'bright']);
        }
      };
      img.onerror = () => resolve(['cozy', 'scandinavian', 'bright']);
      img.src = dataUrl;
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
