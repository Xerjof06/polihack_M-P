import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import {
  CnLeadRequestModalView,
  LeadSubmissionPayload,
} from '@App/features/explore/pages/explore/views/lead-request-modal/lead-request-modal.view';
import type { CoreModels } from '@Core/models';

const PROPERTY_FIXTURE: CoreModels.Property = {
  id: 'prop-cj-01',
  title: 'Apartament scandinav luminos lângă Iulius Parc',
  mode: 'rent',
  price: 620,
  sqm: 52,
  rooms: 2,
  floor: 3,
  totalFloors: 6,
  hasElevator: true,
  buildYear: 2019,
  neighborhoodId: 'gheorgheni',
  neighborhoodName: 'Gheorgheni',
  address: 'Str. Alexandru Vaida Voevod nr. 58, Gheorgheni, Cluj-Napoca',
  lat: 46.7718,
  lng: 23.6272,
  heatingType: 'central_own',
  insulated: true,
  petFriendly: true,
  workFromHomeReady: true,
  naturalLightScore: 9,
  cozyScore: 9,
  vibeTags: ['cozy', 'modern'],
  images: ['/images/properties/prop-cj-01.jpg'],
  description: 'Decomandat, mobilier nordic, centrală proprie.',
  redFlags: [],
  ownerContact: 'Andreea M.',
  vibeMatchPercent: 94,
  fairPriceVerdict: 'fair',
  deltaPercent: -2.5,
};

describe('CnLeadRequestModalView', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnLeadRequestModalView],
    }).compileComponents();
  });

  it('validates required name, contact, and consent before emitting submitLead', () => {
    const fixture = TestBed.createComponent(CnLeadRequestModalView);
    fixture.componentRef.setInput('property', PROPERTY_FIXTURE);
    fixture.componentRef.setInput('chatMessageCount', 4);
    fixture.detectChanges();

    const submitted: LeadSubmissionPayload[] = [];
    fixture.componentInstance.submitLead.subscribe(payload => submitted.push(payload));

    const el = fixture.nativeElement as HTMLElement;
    const form = el.querySelector<HTMLFormElement>('.cnLeadModal__form');
    expect(el.textContent).toContain('4');

    form?.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    expect(submitted.length).toBe(0);
    expect(el.querySelector('.cnLeadModal__error')?.textContent).toContain('numele');

    const nameInput = el.querySelector<HTMLInputElement>('#cn-lead-name');
    const phoneInput = el.querySelector<HTMLInputElement>('#cn-lead-phone');
    const moveInInput = el.querySelector<HTMLInputElement>('#cn-lead-movein');
    const noteInput = el.querySelector<HTMLTextAreaElement>('#cn-lead-note');

    if (nameInput) {
      nameInput.value = 'Alex Popescu';
      nameInput.dispatchEvent(new Event('input'));
    }

    form?.dispatchEvent(new Event('submit'));
    fixture.detectChanges();
    expect(submitted.length).toBe(0);
    expect(el.querySelector('.cnLeadModal__error')?.textContent).toContain('telefon');

    if (phoneInput) {
      phoneInput.value = '+40 745 000 111';
      phoneInput.dispatchEvent(new Event('input'));
    }

    if (moveInInput) {
      moveInInput.value = 'Din ianuarie';
      moveInInput.dispatchEvent(new Event('input'));
    }

    if (noteInput) {
      noteInput.value = 'Pot veni după ora 17:00.';
      noteInput.dispatchEvent(new Event('input'));
    }

    form?.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(submitted).toEqual([
      {
        clientName: 'Alex Popescu',
        clientPhone: '+40 745 000 111',
        clientEmail: null,
        preferredMoveIn: 'Din ianuarie',
        clientNote: 'Pot veni după ora 17:00.',
        consentToShareChat: true,
      },
    ]);
  });

  it('emits closeModal when clicking close button', () => {
    const fixture = TestBed.createComponent(CnLeadRequestModalView);
    fixture.componentRef.setInput('property', PROPERTY_FIXTURE);
    fixture.detectChanges();

    const closeSpy = vi.fn();
    fixture.componentInstance.closeModal.subscribe(closeSpy);

    const closeButton = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>(
      '.cnLeadModal__close',
    );
    closeButton?.click();

    expect(closeSpy).toHaveBeenCalledTimes(1);
  });
});
