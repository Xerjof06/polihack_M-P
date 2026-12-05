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

const RECOMMENDATIONS_CARD: CoreModels.RecommendedPropertiesCard = {
  type: 'RecommendedPropertiesCard',
  heading: 'Recomandări în Gheorgheni',
  items: [
    {
      id: 'prop-cj-32',
      title: 'Apartament 2 camere, Str. Albini',
      neighborhoodName: 'Gheorgheni',
      sqm: 50,
      floor: 2,
      highlight: 'Mobilat modern',
      price: 620,
      mode: 'rent',
      imageUrl: '/images/properties/prop-cj-32.jpg',
    },
    {
      id: 'prop-cj-17',
      title: 'Apartament scandinav 2 camere de vânzare — Iulius Parc',
      neighborhoodName: 'Gheorgheni',
      sqm: 56,
      floor: 0,
      highlight: 'Centrală proprie',
      price: 172000,
      mode: 'buy',
      imageUrl: '',
    },
  ],
};

const RECOMMENDATIONS_ENTRY: AssistantChatEntry = {
  id: 'assistant-rec-1',
  role: 'assistant',
  text: 'Am selectat 2 apartamente potrivite în Gheorgheni:',
  a2uiCards: [RECOMMENDATIONS_CARD],
};

const EDITORIAL_CARDS_ENTRY: AssistantChatEntry = {
  id: 'assistant-cards-1',
  role: 'assistant',
  text: 'Analiza completă:',
  a2uiCards: [
    {
      type: 'FairPriceCard',
      analysis: {
        propertyId: 'prop-cj-32',
        listingPrice: 620,
        pricePerSqm: 12.4,
        neighborhoodMedianPerSqm: 11.5,
        expectedFairPrice: 650,
        verdict: 'fair',
        deltaPercent: -4.6,
        suggestedNegotiationTarget: 600,
        negotiationArgument: 'Preț aliniat cu piața din Gheorgheni.',
        reasoningFactors: ['Centrală proprie: +5%'],
      },
    },
    {
      type: 'TrueCostCard',
      breakdown: {
        propertyId: 'prop-cj-32',
        mode: 'rent',
        monthlyRent: 620,
        estimatedWinterUtilities: 112,
        totalMonthlyRentCost: 732,
        deposit: 620,
        agencyFee: 310,
        upfrontMoveInCost: 1550,
        pricePerSqm: 12,
        estimatedRenovationCost: 0,
        developmentPotentialScore: 8,
        upcomingProjectsSummary: 'Extindere Iulius Parc',
      },
    },
    {
      type: 'PropertyComparator',
      comparison: {
        items: [],
        bestValuePropertyId: 'prop-cj-32',
        lowestTrueCostPropertyId: 'prop-cj-32',
        coziestPropertyId: 'prop-cj-32',
        summary: 'Cel mai bun raport preț/piață: Str. Albini (-4.6%).',
      },
    },
  ],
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

  it('AC-CN-05-3: disables composer submit and quick chips while isRunning is true and displays role="status"', () => {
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
    expect(el.querySelectorAll('.cnAssistantDock__typing .cnAssistantDock__dot').length).toBe(3);

    const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
    expect(sendBtn?.disabled).toBe(true);

    const chips = Array.from(el.querySelectorAll<HTMLButtonElement>('.cnAssistantDock__chip'));
    expect(chips.length).toBe(2);
    expect(chips.every(chip => chip.disabled)).toBe(true);
    chips[0]?.click();

    expect(el.querySelector('.cnA2uiCard--question')).toBeNull();
    expect(sendSpy).not.toHaveBeenCalled();
  });

  it('AC-CN-05-4: omits PreferenceQuestionCard from chat messages to avoid duplicate question boxes', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, QUESTION_ENTRY],
      quickChips: [],
    });

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.cnA2uiCard--question')).toBeNull();
    expect(el.querySelectorAll('.cnA2uiCard__option').length).toBe(0);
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
    const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
    const resetBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__reset');

    if (textarea !== null) {
      textarea.value = 'Text neexpediat';
      textarea.dispatchEvent(new Event('input'));
    }
    fixture.detectChanges();

    resetBtn?.click();
    fixture.detectChanges();

    expect(resetSpy).toHaveBeenCalledTimes(1);
    expect(textarea?.value).toBe('');
    expect(document.activeElement).toBe(textarea);
  });

  it('AC-CN-05-8 & AC-CN-05-9: operates as a dumb view with zero service dependencies and keyboard-accessible native controls', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, RECOMMENDATIONS_ENTRY],
    });
    const el = fixture.nativeElement as HTMLElement;

    expect(fixture.componentInstance).toBeInstanceOf(CnBaseAssistantView);
    expect(el.classList.contains('cnAssistantDock')).toBe(true);
    expect(el.querySelectorAll('button.cnAssistantDock__chip').length).toBe(2);
    expect(el.querySelectorAll('button.cnA2uiCard__item').length).toBe(2);
    expect(el.querySelector('textarea.cnAssistantDock__textarea')).not.toBeNull();
    expect(el.querySelector('button.cnAssistantDock__send')).not.toBeNull();
  });

  it('AC-CN-06-1: renders RecommendedPropertiesCard inline with thumbnail, title, dot-separated metadata, price, and mode pill and emits focusProperty on click and Enter', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, RECOMMENDATIONS_ENTRY],
      quickChips: [],
    });
    const focusSpy = vi.fn();
    fixture.componentInstance.focusProperty.subscribe(focusSpy);

    const el = fixture.nativeElement as HTMLElement;
    const items = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnA2uiCard--recommendations .cnA2uiCard__item'),
    );
    expect(items).toHaveLength(2);

    const first = items[0];
    expect(first?.querySelector('.cnA2uiCard__thumb')?.getAttribute('src')).toBe(
      '/images/properties/prop-cj-32.jpg',
    );
    expect(first?.querySelector('.cnA2uiCard__item-title')?.textContent?.trim()).toBe(
      'Apartament 2 camere, Str. Albini',
    );
    expect(first?.querySelector('.cnA2uiCard__meta')?.textContent?.trim()).toBe(
      'Gheorgheni · 50 mp · Etaj 2 · Mobilat modern',
    );
    expect(first?.querySelector('.cnA2uiCard__price')?.textContent?.trim()).toBe('620 €');
    expect(first?.querySelector('.cnA2uiCard__mode')?.textContent?.trim()).toBe('De închiriat');
    expect(first?.querySelector('.cnA2uiCard__mode')?.classList.contains('is-rent')).toBe(true);

    const second = items[1];
    expect(second?.querySelector('.cnA2uiCard__meta')?.textContent?.trim()).toBe(
      'Gheorgheni · 56 mp · Parter · Centrală proprie',
    );
    expect(second?.querySelector('.cnA2uiCard__price')?.textContent?.trim()).toBe('172.000 €');
    expect(second?.querySelector('.cnA2uiCard__mode')?.textContent?.trim()).toBe('De vânzare');
    expect(second?.querySelector('.cnA2uiCard__mode')?.classList.contains('is-buy')).toBe(true);

    first?.click();
    expect(focusSpy).toHaveBeenCalledWith('prop-cj-32');

    const enterEvent = new KeyboardEvent('keydown', {
      key: 'Enter',
      cancelable: true,
      bubbles: true,
    });
    second?.dispatchEvent(enterEvent);
    expect(enterEvent.defaultPrevented).toBe(true);
    expect(focusSpy).toHaveBeenCalledWith('prop-cj-17');
    expect(focusSpy).toHaveBeenCalledTimes(2);
  });

  it('AC-CN-06-2: falls back to placeholder.jpg when recommendation imageUrl is empty or errors', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, RECOMMENDATIONS_ENTRY],
      quickChips: [],
    });

    const el = fixture.nativeElement as HTMLElement;
    const thumbs = Array.from(el.querySelectorAll<HTMLImageElement>('.cnA2uiCard__thumb'));
    expect(thumbs[1]?.getAttribute('src')).toBe('/images/properties/placeholder.jpg');

    thumbs[0]?.dispatchEvent(new Event('error'));
    fixture.detectChanges();

    expect(thumbs[0]?.getAttribute('src')).toBe('/images/properties/placeholder.jpg');
  });

  it('AC-CN-06-6: renders FairPriceCard, TrueCostCard, and PropertyComparator with zero ✦, BETA, or viewing scheduling chrome', () => {
    const fixture = createView({
      messages: [WELCOME_ENTRY, EDITORIAL_CARDS_ENTRY],
      quickChips: [],
    });

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('.cnA2uiCard').length).toBe(3);
    expect(el.textContent).toContain('Evaluare Fair-Price');
    expect(el.textContent).toContain('Cost Real');
    expect(el.textContent).toContain('Comparație');
    expect(el.textContent).not.toContain('Confirmare vizionare');
    expect(el.textContent).not.toContain('✦');
    expect(el.textContent).not.toContain('BETA');
  });

  it('supports attaching a reference photo, previewing it in the composer, and emitting uploadInspiration on submit', () => {
    const fixture = createView({});
    const uploadSpy = vi.fn();
    fixture.componentInstance.uploadInspiration.subscribe(uploadSpy);

    const originalFileReader = globalThis.FileReader;
    class MockFileReader {
      public result: string | ArrayBuffer | null = null;
      public onload: (() => void) | null = null;

      public readAsDataURL(): void {
        this.result = 'data:image/jpeg;base64,REF_IMAGE_DATA';
        this.onload?.();
      }
    }
    vi.stubGlobal('FileReader', MockFileReader);

    try {
      const el = fixture.nativeElement as HTMLElement;
      const fileInput = el.querySelector<HTMLInputElement>('input[type="file"]');
      const sendBtn = el.querySelector<HTMLButtonElement>('.cnAssistantDock__send');
      const textarea = el.querySelector<HTMLTextAreaElement>('.cnAssistantDock__textarea');
      expect(fileInput).not.toBeNull();
      expect(sendBtn?.disabled).toBe(true);

      const file = new File(['pixels'], 'living-scandinav-luminos.jpg', { type: 'image/jpeg' });
      Object.defineProperty(fileInput, 'files', { value: [file], configurable: true });
      fileInput?.dispatchEvent(new Event('change'));
      fixture.detectChanges();

      expect(el.querySelector('.cnAssistantDock__attachment')).not.toBeNull();
      expect(el.querySelector('.cnAssistantDock__attachment-name')?.textContent?.trim()).toBe(
        'living-scandinav-luminos.jpg',
      );
      expect(sendBtn?.disabled).toBe(false);

      if (textarea !== null) {
        textarea.value = 'Ceva similar în București';
        textarea.dispatchEvent(new Event('input'));
      }
      fixture.detectChanges();

      sendBtn?.click();
      fixture.detectChanges();

      expect(uploadSpy).toHaveBeenCalledTimes(1);
      expect(uploadSpy).toHaveBeenCalledWith({
        imageDataUrl: 'data:image/jpeg;base64,REF_IMAGE_DATA',
        fileName: 'living-scandinav-luminos.jpg',
        vibeHints: expect.arrayContaining(['scandinavian', 'bright', 'cozy']),
        customPrompt: 'Ceva similar în București',
      });
      expect(el.querySelector('.cnAssistantDock__attachment')).toBeNull();
    } finally {
      vi.stubGlobal('FileReader', originalFileReader);
    }
  });

  it('handles buy-mode TrueCostCard and minimal optional A2UI fields gracefully without throwing', () => {
    const minimalCardsEntry: AssistantChatEntry = {
      id: 'assistant-minimal-cards',
      role: 'assistant',
      text: 'Rezumat achiziție:',
      a2uiCards: [
        {
          type: 'FairPriceCard',
          analysis: {
            propertyId: 'prop-cj-17',
            listingPrice: 172000,
            pricePerSqm: 3071,
            neighborhoodMedianPerSqm: 2750,
            expectedFairPrice: 165000,
            verdict: 'fair',
            deltaPercent: 4.2,
            suggestedNegotiationTarget: 165000,
            negotiationArgument: '',
            reasoningFactors: [],
          },
        },
        {
          type: 'TrueCostCard',
          breakdown: {
            propertyId: 'prop-cj-17',
            mode: 'buy',
            monthlyRent: 0,
            estimatedWinterUtilities: 0,
            totalMonthlyRentCost: 0,
            deposit: 0,
            agencyFee: 0,
            upfrontMoveInCost: 172000,
            pricePerSqm: 3071,
            estimatedRenovationCost: 0,
            developmentPotentialScore: 9,
            upcomingProjectsSummary: '',
          },
        },
        {
          type: 'RecommendedPropertiesCard',
          heading: 'Recomandări',
          items: [],
        },
      ],
    };

    const fixture = createView({
      messages: [WELCOME_ENTRY, minimalCardsEntry],
      quickChips: [],
    });

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelectorAll('.cnA2uiCard').length).toBe(3);
    expect(el.textContent).toContain('Evaluare Fair-Price');
    expect(el.textContent).toContain('Cost Real');
    expect(el.querySelectorAll('.cnA2uiCard__item').length).toBe(0);
  });

  it('renders **bold** markdown segments as <strong> elements without literal asterisks', () => {
    const boldEntry: AssistantChatEntry = {
      id: 'assistant-bold-test',
      role: 'assistant',
      text: 'Am selectat **3 apartamente** potrivite în **Zorilor** (3 total):',
    };

    const fixture = createView({
      messages: [boldEntry],
      quickChips: [],
    });

    const el = fixture.nativeElement as HTMLElement;
    const strongNodes = Array.from(el.querySelectorAll('.cnAssistantDock__text strong')).map(node =>
      node.textContent?.trim(),
    );
    expect(strongNodes).toEqual(['3 apartamente', 'Zorilor']);
    expect(el.querySelector('.cnAssistantDock__text')?.textContent).not.toContain('**');
  });
});
