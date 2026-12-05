import { signal } from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import {
  PLACEHOLDER_PROPERTY_IMAGE,
  formatFloorLabel,
  formatListingPrice,
} from '@App/features/explore/helpers/property-display.helper';
import type { CoreModels } from '@Core/models';

export abstract class CnBaseAssistantView {
  private readonly _answeredQuestions = signal<ReadonlyMap<string, string>>(new Map());
  private readonly _failedImageIds = signal<ReadonlySet<string>>(new Set());

  protected readonly promptText = signal<string>('');

  protected abstract isBusy(): boolean;

  protected abstract emitPrompt(prompt: string): void;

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

    if (trimmed.length === 0 || this.isBusy()) {
      return;
    }

    this.promptText.set('');
    this.emitPrompt(trimmed);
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

  private questionKey(entryId: string, questionId: string): string {
    return `${entryId}:${questionId}`;
  }
}
