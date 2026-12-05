import { signal } from '@angular/core';
import { formatEurAmount } from '@App/features/explore/helpers/price-format.helper';
import type { CoreModels } from '@Core/models';

export abstract class CnBaseAssistantView {
  private readonly _answeredQuestions = signal<ReadonlyMap<string, string>>(new Map());

  protected readonly promptText = signal<string>('');

  protected abstract isBusy(): boolean;

  protected abstract emitPrompt(prompt: string): void;

  protected abstract emitReset(): void;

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
