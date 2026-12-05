import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { CnAssistantDockView } from '@App/features/explore/pages/explore/views/assistant-dock/assistant-dock.view';
import { CnBaseAssistantView } from '@App/features/explore/pages/explore/views/base-assistant.view';
import type { AssistantChatEntry } from '@App/features/explore/services/workspace-state.service';
import type { CoreModels } from '@Core/models';

const WELCOME_ENTRY: AssistantChatEntry = {
  id: 'welcome-msg',
  role: 'assistant',
  text: 'Bună! Spune-mi ce locuință cauți în Cluj-Napoca sau alege o opțiune de pornire.',
};

const STARTER_CHIPS: readonly CoreModels.QuickChip[] = [
  {
    id: 'chip-rent',
    label: 'Apartament de închiriat',
    prompt: 'Caut un apartament de închiriat în Cluj-Napoca',
    icon: 'home',
  },
  {
    id: 'chip-buy',
    label: 'Apartament de cumpărat',
    prompt: 'Caut un apartament de cumpărat în Cluj-Napoca',
    icon: 'key',
  },
];

const QUESTION_CARD: CoreModels.PreferenceQuestionCard = {
  type: 'PreferenceQuestionCard',
  questionId: 'pref-mode',
  question: 'Ce tip de tranzacție preferi?',
  options: [
    { id: 'opt-rent', label: 'De închiriat', prompt: 'Vreau de închiriat' },
    { id: 'opt-buy', label: 'De cumpărat', prompt: 'Vreau de cumpărat' },
  ],
};

const QUESTION_ENTRY: AssistantChatEntry = {
  id: 'assistant-q1',
  role: 'assistant',
  text: 'Te ajut să restrângem rapid căutarea:',
  a2uiCards: [QUESTION_CARD],
};

describe('CnAssistantDockView', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnAssistantDockView],
    }).compileComponents();
  });

  function createView(options: {
    messages?: readonly AssistantChatEntry[];
    quickChips?: readonly CoreModels.QuickChip[];
    isRunning?: boolean;
    activeStep?: string | null;
  }) {
    const fixture = TestBed.createComponent(CnAssistantDockView);
    fixture.componentRef.setInput('messages', options.messages ?? [WELCOME_ENTRY]);
    fixture.componentRef.setInput('quickChips', options.quickChips ?? STARTER_CHIPS);
    fixture.componentRef.setInput('isRunning', options.isRunning ?? false);
    fixture.componentRef.setInput('activeStep', options.activeStep ?? null);
    fixture.detectChanges();

    return fixture;
  }

  it('AC-CN-05-1: renders Asistent imobiliar header and Conversație nouă button with zero ✦ or BETA chrome', () => {
    const fixture = createView({});
    const el = fixture.nativeElement as HTMLElement;

    expect(el.querySelector('.cnAssistantDock__title')?.textContent?.trim()).toBe(
      'Asistent imobiliar',
    );
    expect(el.querySelector('.cnAssistantDock__reset')?.textContent?.trim()).toBe(
      'Conversație nouă',
    );
    expect(el.querySelector('.cnAssistantDock__sparkle')).toBeNull();
    expect(el.querySelector('.cnAssistantDock__beta')).toBeNull();
    expect(el.textContent).not.toContain('✦');
    expect(el.textContent).not.toContain('BETA');

    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    expect(textarea?.getAttribute('placeholder')).toBe('Scrie zona sau preferințele tale');
    expect(sendBtn?.textContent?.trim()).toBe('→');
  });

  it('AC-CN-05-2: ignores empty/whitespace submits, sends on Enter, and allows newline on Shift+Enter', () => {
    const fixture = createView({});
    const sendSpy = vi.fn();
    fixture.componentInstance.sendPrompt.subscribe(sendSpy);

    const el = fixture.nativeElement as HTMLElement;
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    expect(textarea).not.toBeNull();
    expect(sendBtn).not.toBeNull();

    expect(sendBtn?.disabled).toBe(true);

    if (textarea !== null) {
      textarea.value = '   ';
      textarea.dispatchEvent(new Event('input'));
    }
    fixture.detectChanges();
    expect(sendBtn?.disabled).toBe(true);

    textarea?.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    expect(sendSpy).not.toHaveBeenCalled();

    if (textarea !== null) {
      textarea.value = '2 camere în Gheorgheni';
      textarea.dispatchEvent(new Event('input'));
    }
    fixture.detectChanges();
    expect(sendBtn?.disabled).toBe(false);

    const shiftEnterEvent = new KeyboardEvent('keydown', {
      key: 'Enter',
      shiftKey: true,
      cancelable: true,
      bubbles: true,
    });
    textarea?.dispatchEvent(shiftEnterEvent);
    expect(shiftEnterEvent.defaultPrevented).toBe(false);
    expect(sendSpy).not.toHaveBeenCalled();

    const enterEvent = new KeyboardEvent('keydown', {
      key: 'Enter',
      cancelable: true,
      bubbles: true,
    });
    textarea?.dispatchEvent(enterEvent);
    fixture.detectChanges();

    expect(enterEvent.defaultPrevented).toBe(true);
    expect(sendSpy).toHaveBeenCalledTimes(1);
    expect(sendSpy).toHaveBeenCalledWith('2 camere în Gheorgheni');
    expect(textarea?.value).toBe('');
  });

  it('AC-CN-05-3: disables composer submit, quick chips, and PreferenceQuestionCard options while isRunning is true and displays role="status"', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, QUESTION_ENTRY],
      isRunning: true,
      activeStep: 'Analizez preferințele tale...',
    });
    const sendSpy = vi.fn();
    fixture.componentInstance.sendPrompt.subscribe(sendSpy);

    const el = fixture.nativeElement as HTMLElement;
    const statusBar = el.querySelector('[role="status"]');
    expect(statusBar?.textContent?.trim()).toBe('Analizez preferințele tale...');

    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    expect(sendBtn?.disabled).toBe(true);

    const chips = Array.from(el.querySelectorAll<HTMLButtonElement>('.cnAssistantDock__chip'));
    expect(chips.length).toBe(2);
    expect(chips.every(chip => chip.disabled)).toBe(true);
    chips[0]?.click();

    const options = Array.from(el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard__option'));
    expect(options.length).toBe(2);
    expect(options.every(opt => opt.disabled)).toBe(true);
    options[0]?.click();

    expect(sendSpy).not.toHaveBeenCalled();
  });

  it('AC-CN-05-4: renders PreferenceQuestionCard options, marks clicked option selected, locks card, and emits option prompt once', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, QUESTION_ENTRY],
      quickChips: [],
    });
    const sendSpy = vi.fn();
    fixture.componentInstance.sendPrompt.subscribe(sendSpy);

    const el = fixture.nativeElement as HTMLElement;
    const card = el.querySelector('.cnA2uiCard--question');
    const options = Array.from(el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard__option'));

    expect(card?.querySelector('.cnA2uiCard__question')?.textContent?.trim()).toBe(
      'Ce tip de tranzacție preferi?',
    );
    expect(options.length).toBe(2);
    expect(card?.classList.contains('is-answered')).toBe(false);

    options[0]?.click();
    fixture.detectChanges();

    expect(sendSpy).toHaveBeenCalledTimes(1);
    expect(sendSpy).toHaveBeenCalledWith('Vreau de închiriat');
    expect(card?.classList.contains('is-answered')).toBe(true);
    expect(options[0]?.classList.contains('is-selected')).toBe(true);
    expect(options[0]?.getAttribute('aria-pressed')).toBe('true');
    expect(options.every(opt => opt.disabled)).toBe(true);

    options[1]?.click();
    options[0]?.click();
    expect(sendSpy).toHaveBeenCalledTimes(1);
  });

  it('AC-CN-05-5: scrolls .cnAssistantDock__messages to bottom when new messages arrive while keeping header and composer pinned', () => {
    const fixture = createView({ messages: [WELCOME_ENTRY] });
    const el = fixture.nativeElement as HTMLElement;
    const messagesBox = el.querySelector<HTMLDivElement>('.cnAssistantDock__messages');
    expect(messagesBox).not.toBeNull();
    expect(el.querySelector('.cnAssistantDock__header')?.parentElement).toBe(el);
    expect(el.querySelector('.cnAssistantDock__composer')?.parentElement).toBe(el);

    if (messagesBox !== null) {
      Object.defineProperty(messagesBox, 'scrollHeight', { value: 640, configurable: true });
      messagesBox.scrollTo = vi.fn();
    }

    const userMsg: AssistantChatEntry = {
      id: 'user-1',
      role: 'user',
      text: 'Vreau să caut o locuință',
    };
    fixture.componentRef.setInput('messages', [WELCOME_ENTRY, userMsg, QUESTION_ENTRY]);
    fixture.detectChanges();

    expect(messagesBox?.scrollTop).toBe(640);
    expect(messagesBox?.scrollTo).toHaveBeenCalledWith({ top: 640, behavior: 'smooth' });
  });

  it('AC-CN-05-6: clicking Conversație nouă clears input, unlocks answered state, emits resetChat, and focuses composer', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, QUESTION_ENTRY],
    });
    const resetSpy = vi.fn();
    fixture.componentInstance.resetChat.subscribe(resetSpy);

    const el = fixture.nativeElement as HTMLElement;
    const option = el.querySelector<HTMLButtonElement>('.cnA2uiCard__option');
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const resetBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__reset');

    option?.click();
    if (textarea !== null) {
      textarea.value = 'Text neexpediat';
      textarea.dispatchEvent(new Event('input'));
    }
    fixture.detectChanges();

    expect(el.querySelector('.cnA2uiCard--question')?.classList.contains('is-answered')).toBe(true);

    resetBtn?.click();
    fixture.detectChanges();

    expect(resetSpy).toHaveBeenCalledTimes(1);
    expect(textarea?.value).toBe('');
    expect(document.activeElement).toBe(textarea);
    expect(el.querySelector('.cnA2uiCard--question')?.classList.contains('is-answered')).toBe(
      false,
    );
  });

  it('AC-CN-05-8 & AC-CN-05-9: operates as a dumb view with zero service dependencies and keyboard-accessible native controls', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, QUESTION_ENTRY],
    });
    const el = fixture.nativeElement as HTMLElement;

    expect(fixture.componentInstance).toBeInstanceOf(CnBaseAssistantView);
    expect(el.classList.contains('cnAssistantDock')).toBe(true);
    expect(el.querySelectorAll('button.cnAssistantDock__chip').length).toBe(2);
    expect(el.querySelectorAll('button.cnA2uiCard__option').length).toBe(2);
    expect(el.querySelector('textarea.cnAssistantDock__textarea')).not.toBeNull();
    expect(el.querySelector('button.cnAssistantDock__send')).not.toBeNull();
  });
});
