import { signal } from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import {
  PLACEHOLDER_PROPERTY_IMAGE,
  formatFloorLabel,
  formatListingPrice,
} from '@App/features/explore/helpers/property-display.helper';
import type { CoreModels } from '@Core/models';

export interface PendingReferenceImage {
  readonly imageDataUrl: string;
  readonly fileName: string;
  readonly vibeHints: readonly string[];
}

export interface ReferencePhotoSubmission {
  readonly imageDataUrl: string;
  readonly vibeHints: readonly string[];
  readonly fileName: string;
  readonly customPrompt?: string;
}

export abstract class CnBaseAssistantView {
  private readonly _answeredQuestions = signal<ReadonlyMap<string, string>>(new Map());
  private readonly _failedImageIds = signal<ReadonlySet<string>>(new Set());

  protected readonly promptText = signal<string>('');
  protected readonly pendingImage = signal<PendingReferenceImage | null>(null);

  protected abstract isBusy(): boolean;

  protected abstract emitPrompt(prompt: string): void;

  protected abstract emitUploadReference(submission: ReferencePhotoSubmission): void;

  protected abstract emitReset(): void;

  protected abstract emitFocusProperty(propertyId: string): void;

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
    const attached = this.pendingImage();

    if (this.isBusy()) {
      return;
    }

    if (attached !== null) {
      const combinedHints = this.inferReferenceVibeHints(attached.fileName, trimmed);
      this.pendingImage.set(null);
      this.promptText.set('');
      this.emitUploadReference({
        imageDataUrl: attached.imageDataUrl,
        vibeHints: combinedHints,
        fileName: attached.fileName,
        customPrompt: trimmed.length > 0 ? trimmed : undefined,
      });

      return;
    }

    if (trimmed.length === 0) {
      return;
    }

    this.promptText.set('');
    this.emitPrompt(trimmed);
  }

  protected attachReferenceFile(file: File): void {
    if (this.isBusy() || !file.type.startsWith('image/')) {
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === 'string' && reader.result.length > 0) {
        this.pendingImage.set({
          imageDataUrl: reader.result,
          fileName: file.name,
          vibeHints: this.inferReferenceVibeHints(file.name, this.promptText()),
        });
      }
    };
    reader.readAsDataURL(file);
  }

  protected removePendingImage(): void {
    this.pendingImage.set(null);
  }

  protected inferReferenceVibeHints(fileName: string, note: string): readonly string[] {
    const normalized = `${fileName} ${note}`
      .normalize('NFD')
      .replace(/[\u0300-\u036f]/g, '')
      .toLowerCase();
    const hints = new Set<string>();

    if (/(scandinav|nordic|lemn|oak|wood|minimal)/.test(normalized)) {
      hints.add('scandinavian');
    }

    if (/(modern|contemporan|sleek|loft|studio)/.test(normalized)) {
      hints.add('modern');
    }

    if (/(cozy|boho|cald|warm|primitor|living)/.test(normalized)) {
      hints.add('cozy');
    }

    if (/(lumin|bright|sun|insorit|window|fereastr)/.test(normalized)) {
      hints.add('bright');
    }

    if (/(casa|house|villa|vila|curte|gradin|garden|yard)/.test(normalized)) {
      hints.add('house');
      hints.add('garden');
      hints.add('quiet');
    }

    if (/(balcon|teras|terrace|balcony)/.test(normalized)) {
      hints.add('balcony');
    }

    if (/(linist|quiet|parc|park|verde|green)/.test(normalized)) {
      hints.add('quiet');
    }

    if (hints.size === 0) {
      return ['modern', 'cozy', 'bright'];
    }

    return Array.from(hints);
  }

  protected onChipClick(chip: CoreModels.QuickChip): void {
    if (this.isBusy()) {
      return;
    }

    this.emitPrompt(chip.prompt);
  }

  protected resetConversation(composer?: HTMLTextAreaElement): void {
    this.resetAnsweredQuestions();
    if (this._failedImageIds().size > 0) {
      this._failedImageIds.set(new Set());
    }
    this.pendingImage.set(null);
    this.promptText.set('');
    this.emitReset();
    composer?.focus();
  }

  protected resetAnsweredQuestions(): void {
    if (this._answeredQuestions().size > 0) {
      this._answeredQuestions.set(new Map());
    }
  }

  protected isQuestionAnswered(entryId: string, questionId: string): boolean {
    return this._answeredQuestions().has(this.questionKey(entryId, questionId));
  }

  protected isOptionSelected(entryId: string, questionId: string, optionId: string): boolean {
    return this._answeredQuestions().get(this.questionKey(entryId, questionId)) === optionId;
  }

  protected onSelectPreferenceOption(
    entryId: string,
    questionId: string,
    option: CoreModels.PreferenceOption,
  ): void {
    const key = this.questionKey(entryId, questionId);

    if (this.isBusy() || this._answeredQuestions().has(key)) {
      return;
    }

    this._answeredQuestions.update(current => {
      const next = new Map(current);
      next.set(key, option.id);

      return next;
    });

    this.emitPrompt(option.prompt);
  }

  protected resolveRecommendationImageSrc(item: CoreModels.RecommendedPropertyItem): string {
    if (this._failedImageIds().has(item.id)) {
      return PLACEHOLDER_PROPERTY_IMAGE;
    }

    const imageUrl = item.imageUrl.trim();

    return imageUrl.length > 0 ? imageUrl : PLACEHOLDER_PROPERTY_IMAGE;
  }

  protected onRecommendationImageError(itemId: string, event: Event): void {
    if (this._failedImageIds().has(itemId)) {
      return;
    }

    this._failedImageIds.update(current => {
      const next = new Set(current);
      next.add(itemId);

      return next;
    });

    const target = event.target;

    if (target instanceof HTMLImageElement && !target.src.endsWith(PLACEHOLDER_PROPERTY_IMAGE)) {
      target.src = PLACEHOLDER_PROPERTY_IMAGE;
    }
  }

  protected formatRecommendationMeta(item: CoreModels.RecommendedPropertyItem): string {
    const highlight = item.highlight.trim();
    const parts = [item.neighborhoodName, `${item.sqm} mp`, formatFloorLabel(item.floor)];

    if (highlight.length > 0) {
      parts.push(highlight);
    }

    return parts.join(' · ');
  }

  protected formatRecommendationPrice(item: CoreModels.RecommendedPropertyItem): string {
    return formatListingPrice(item.price);
  }

  protected modeLabel(mode: CoreModels.ListingMode): string {
    return mode === 'rent' ? 'De închiriat' : 'De vânzare';
  }

  protected onRecommendationKeydown(event: Event, propertyId: string): void {
    event.preventDefault();
    this.emitFocusProperty(propertyId);
  }

  protected scrollContainerToBottom(container: HTMLElement): void {
    container.scrollTop = container.scrollHeight;

    if (typeof container.scrollTo === 'function') {
      container.scrollTo({
        top: container.scrollHeight,
        behavior: 'smooth',
      });
    }
  }

  protected formatAmount(amount: number): string {
    return formatEurAmount(amount);
  }

  protected formatMessageSegments(
    text: string,
  ): readonly { readonly text: string; readonly bold: boolean }[] {
    const segments: { readonly text: string; readonly bold: boolean }[] = [];
    const boldPattern = /\*\*([^*]+)\*\*/g;
    let lastIndex = 0;

    for (const match of text.matchAll(boldPattern)) {
      const start = match.index ?? 0;

      if (start > lastIndex) {
        segments.push({ text: text.slice(lastIndex, start), bold: false });
      }

      segments.push({ text: match[1] ?? '', bold: true });
      lastIndex = start + match[0].length;
    }

    if (lastIndex < text.length || segments.length === 0) {
      segments.push({ text: text.slice(lastIndex), bold: false });
    }

    return segments;
  }

  private questionKey(entryId: string, questionId: string): string {
    return `${entryId}:${questionId}`;
  }
}
