import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { CnAgencyPage } from '@App/features/agency/pages/agency/agency.page';
import { CnLeadsApiService } from '@Core/services/leads-api.service';
import { CnMockLeadsApiService } from '@Core/services/mocks/mock-leads-api.service';

describe('CnAgencyPage', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnAgencyPage],
      providers: [{ provide: CnLeadsApiService, useClass: CnMockLeadsApiService }],
    }).compileComponents();
  });

  async function waitForMockLatency(): Promise<void> {
    await new Promise(resolve => setTimeout(resolve, 260));
  }

  it('renders pre-qualified AI lead cards with Match %, summary, expandable chat transcript, and status controls', async () => {
    const fixture = TestBed.createComponent(CnAgencyPage);
    fixture.detectChanges();

    await waitForMockLatency();
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const cards = Array.from(el.querySelectorAll('.cnLeadCard'));
    expect(cards.length).toBe(3);

    expect(el.querySelector('.cnAgency__title')?.textContent?.trim()).toBe(
      'Lead-uri pre-calificate (3)',
    );

    const firstCard = cards[0];
    expect(firstCard?.querySelector('.cnLeadCard__client')?.textContent?.trim()).toBe(
      'Alex Popescu',
    );
    expect(firstCard?.querySelector('.cnLeadCard__match')?.textContent?.trim()).toBe('Match 92%');
    expect(firstCard?.querySelector('.cnLeadCard__highlight')?.textContent).toContain('Match 92%');
    expect(firstCard?.querySelector('.cnLeadCard__summary-text')?.textContent).toContain(
      'Gheorgheni',
    );

    expect(firstCard?.querySelector('.cnLeadCard__chat-list')).toBeNull();
    const toggleButton = firstCard?.querySelector<HTMLButtonElement>('.cnLeadCard__chat-toggle');
    toggleButton?.click();
    fixture.detectChanges();

    const chatMessages = firstCard?.querySelectorAll('.cnLeadCard__chat-item');
    expect(chatMessages?.length).toBe(4);

    const filterButtons = Array.from(
      el.querySelectorAll<HTMLButtonElement>('.cnAgency__filter-btn'),
    );
    const contactedFilter = filterButtons.find(btn => btn.textContent?.includes('Contactate'));
    contactedFilter?.click();
    fixture.detectChanges();

    expect(el.querySelectorAll('.cnLeadCard').length).toBe(1);
    expect(el.querySelector('.cnLeadCard__client')?.textContent?.trim()).toBe('Andrei Ionescu');

    const allFilter = filterButtons.find(btn => btn.textContent?.includes('Toate'));
    allFilter?.click();
    fixture.detectChanges();

    const activeFirstCard = el.querySelectorAll('.cnLeadCard')[0];
    const scheduleButton = Array.from(
      activeFirstCard?.querySelectorAll<HTMLButtonElement>('.cnLeadCard__action-btn') ?? [],
    ).find(btn => btn.textContent?.includes('Programează vizionare'));
    scheduleButton?.click();

    await waitForMockLatency();
    fixture.detectChanges();

    const refreshedFirstCard = el.querySelectorAll('.cnLeadCard')[0];
    expect(refreshedFirstCard?.querySelector('.cnLeadCard__status')?.textContent?.trim()).toBe(
      'Vizionare programată',
    );
  });
});
