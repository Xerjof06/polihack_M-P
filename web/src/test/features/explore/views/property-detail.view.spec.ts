import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { PLACEHOLDER_PROPERTY_IMAGE } from '@App/features/explore/helpers/property-display.helper';
import { CnBasePropertyView } from '@App/features/explore/pages/explore/views/base-property.view';
import { CnPropertyDetailView } from '@App/features/explore/pages/explore/views/property-detail/property-detail.view';
import type { CoreModels } from '@Core/models';

const ANALYSIS_FIXTURE: CoreModels.PropertyAnalysis = {
  property: {
    id: 'prop-cj-29',
    title: 'Ap. 2 camere, Str. Napoca',
    mode: 'rent',
    price: 650,
    sqm: 56,
    rooms: 2,
    floor: 3,
    totalFloors: 4,
    hasElevator: true,
    buildYear: 2018,
    neighborhoodId: 'centru',
    neighborhoodName: 'Centru',
    address: 'Str. Napoca nr. 14, Centru',
    lat: 46.7688,
    lng: 23.5881,
    heatingType: 'central_own',
    insulated: true,
    petFriendly: false,
    workFromHomeReady: true,
    naturalLightScore: 9,
    cozyScore: 9,
    vibeTags: ['modern', 'cozy'],
    images: ['/images/properties/prop-cj-29.jpg'],
    description: 'Mobilat modern în inima Clujului, la 2 minute de Piața Unirii.',
    redFlags: [],
    ownerContact: 'Irina V.',
    vibeMatchPercent: 95,
    fairPriceVerdict: 'great_deal',
    deltaPercent: -12.5,
  },
  neighborhood: {
    id: 'centru',
    name: 'Centru',
    city: 'Cluj-Napoca',
    avgRentPerSqm: 13.8,
    avgBuyPerSqm: 3250,
    developmentPotentialScore: 8,
    quietnessScore: 5,
    transitScore: 10,
    upcomingProjects: ['Pietonalizarea străzilor adiacente Pieței Unirii'],
  },
  fairPrice: {
    propertyId: 'prop-cj-29',
    listingPrice: 650,
    pricePerSqm: 11.61,
    neighborhoodMedianPerSqm: 13.8,
    expectedFairPrice: 840,
    verdict: 'great_deal',
    deltaPercent: -22.6,
    suggestedNegotiationTarget: 650,
    negotiationArgument: 'Preț excelent pentru zona Centru.',
    reasoningFactors: ['Media cartierului Centru: 13.8 EUR/mp'],
  },
  trueCost: {
    propertyId: 'prop-cj-29',
    mode: 'rent',
    monthlyRent: 650,
    estimatedWinterUtilities: 121,
    totalMonthlyRentCost: 771,
    deposit: 650,
    agencyFee: 325,
    upfrontMoveInCost: 1625,
    pricePerSqm: 12,
    estimatedRenovationCost: 0,
    developmentPotentialScore: 8,
    upcomingProjectsSummary: 'Pietonalizarea străzilor adiacente Pieței Unirii',
  },
};

describe('CnPropertyDetailView', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CnPropertyDetailView],
    }).compileComponents();
  });

  it('AC-CN-03-5: moves focus to the detail heading on open and renders description, analysis, and photo without red-flag banners', () => {
    const fixture = TestBed.createComponent(CnPropertyDetailView);
    fixture.componentRef.setInput('analysis', {
      ...ANALYSIS_FIXTURE,
      property: {
        ...ANALYSIS_FIXTURE.property,
        redFlags: ['Semnal de risc test'],
      },
    });
    fixture.componentRef.setInput('isFavorite', false);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const heading = el.querySelector<HTMLHeadingElement>('.cnPropertyDetail__title');

    expect(fixture.componentInstance).toBeInstanceOf(CnBasePropertyView);
    expect(heading).not.toBeNull();
    expect(heading?.getAttribute('tabindex')).toBe('-1');
    expect(document.activeElement).toBe(heading);
    expect(el.textContent).toContain('Ap. 2 camere, Str. Napoca');
    expect(el.textContent).toContain('650 €');
    expect(el.textContent).not.toContain('650 €/lună');
    expect(el.textContent).toContain('Detalii locuință');
    expect(el.textContent).toContain('Preț & Localizare');
    expect(el.textContent).toContain('Geam la baie');
    expect(el.textContent).not.toContain('Analiză Fair-Price');
    expect(el.textContent).not.toContain('Potențial Cartier');
    expect(el.textContent).not.toContain('Programează vizionare');
    expect(el.textContent).not.toContain('Semnale de risc');
    expect(el.querySelector('.cnPropertyDetail__redflags')).toBeNull();
    expect(el.querySelector<HTMLImageElement>('.cnPropertyDetail__img')?.getAttribute('src')).toBe(
      '/images/properties/prop-cj-29.jpg',
    );
  });

  it('AC-CN-03-3 & AC-CN-03-6: falls back to placeholder.jpg on broken hero image and emits backToGrid on Înapoi la listă', () => {
    const brokenAnalysis: CoreModels.PropertyAnalysis = {
      ...ANALYSIS_FIXTURE,
      property: {
        ...ANALYSIS_FIXTURE.property,
        id: 'prop-cj-36',
        images: ['/images/properties/missing-photo-fallback.jpg'],
      },
    };

    const fixture = TestBed.createComponent(CnPropertyDetailView);
    fixture.componentRef.setInput('analysis', brokenAnalysis);
    fixture.componentRef.setInput('isFavorite', false);
    const backSpy = vi.fn();
    fixture.componentInstance.backToGrid.subscribe(backSpy);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    const img = el.querySelector<HTMLImageElement>('.cnPropertyDetail__img');
    img?.dispatchEvent(new Event('error'));
    fixture.detectChanges();
    expect(img?.getAttribute('src')).toBe(PLACEHOLDER_PROPERTY_IMAGE);

    const backButton = el.querySelector<HTMLButtonElement>('.cnPropertyDetail__topbar button');
    expect(backButton?.textContent).toContain('Înapoi la listă');
    backButton?.click();
    expect(backSpy).toHaveBeenCalledTimes(1);
  });
});
