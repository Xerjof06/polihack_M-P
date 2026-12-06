import { describe, expect, it } from 'vitest';
import type { CoreModels } from '@Core/models';
import {
  AGENT_ERROR_TRIGGER,
  mergeParsedPreferences,
  parseRomanianPreferences,
} from '@Core/services/mocks/preference-parser.helper';

const BASE_FILTERS: CoreModels.PropertyFilters = {
  mode: 'all',
  maxPrice: null,
  minSqm: null,
  rooms: null,
  neighborhoodId: null,
  vibeTags: [],
  petFriendly: false,
  centralHeatingOnly: false,
  workFromHomeReady: false,
  excludeIds: [],
  searchQuery: null,
};

describe('parseRomanianPreferences', () => {
  it('AC-CN-04-5: normalizes Romanian diacritics and extracts mode, neighborhood, street, rooms, budget, and features', () => {
    const mockupParsed = parseRomanianPreferences(
      'Vreau un apartament de 2 camere de închiriat în Gheorgheni, mobilat modern.',
    );

    expect(mockupParsed.intent).toBe('search');
    expect(mockupParsed.mode).toBe('rent');
    expect(mockupParsed.neighborhoodId).toBe('gheorgheni');
    expect(mockupParsed.rooms).toBe(2);
    expect(mockupParsed.vibeTags).toContain('modern');
    expect(mockupParsed.featureKeywords).toContain('modern');
    expect(mockupParsed.hasExplicitCriteria).toBe(true);

    const diacriticFreeParsed = parseRomanianPreferences('garsoniera zorilor sub 450 euro');
    expect(diacriticFreeParsed.rooms).toBe(1);
    expect(diacriticFreeParsed.neighborhoodId).toBe('zorilor');
    expect(diacriticFreeParsed.maxPrice).toBe(450);

    const manasturBuy = parseRomanianPreferences(
      'Caut 3 camere de cumpărat în manastur până la 150.000 euro, aproape de parc, centrală, pet-friendly și birou wfh, liniștit',
    );
    expect(manasturBuy.mode).toBe('buy');
    expect(manasturBuy.neighborhoodId).toBe('manastur');
    expect(manasturBuy.rooms).toBe(3);
    expect(manasturBuy.maxPrice).toBe(150000);
    expect(manasturBuy.centralHeatingOnly).toBe(true);
    expect(manasturBuy.petFriendly).toBe(true);
    expect(manasturBuy.workFromHomeReady).toBe(true);
    expect(manasturBuy.featureKeywords).toEqual(
      expect.arrayContaining(['parc', 'centrala', 'pet-friendly', 'wfh', 'quiet']),
    );

    const streetParsed = parseRomanianPreferences(
      'Apartament pe strada observatorului maxim 700 euro',
    );
    expect(streetParsed.searchQuery).toBe('observator');
    expect(streetParsed.maxPrice).toBe(700);

    const bucharestParsed = parseRomanianPreferences('Apartament de închiriat în bucuresti');
    expect(bucharestParsed.mode).toBe('rent');
    expect(bucharestParsed.searchQuery).toBe('București');

    const brasovParsed = parseRomanianPreferences('Casă în Brașov');
    expect(brasovParsed.houseOnly).toBe(true);
    expect(brasovParsed.searchQuery).toBe('Brașov');

    expect(mockupParsed.requestedCount).toBeNull();
    expect(parseRomanianPreferences('Arată-mi 5 apartamente în Cluj').requestedCount).toBe(5);
    expect(parseRomanianPreferences('Dă-mi 4 case').requestedCount).toBe(4);
    expect(parseRomanianPreferences('Dă-mi 4 case').houseOnly).toBe(true);
    expect(parseRomanianPreferences('Un singur apartament în Gheorgheni').requestedCount).toBe(1);
    expect(parseRomanianPreferences('Top 6 locuințe în Cluj').requestedCount).toBe(6);
    expect(parseRomanianPreferences('Vreau patru apartamente de închiriat').requestedCount).toBe(4);
  });

  it('AC-CN-04-5: recognizes broad queries, follow-up intents, and __agent_error__', () => {
    const broad = parseRomanianPreferences('Vreau să caut o locuință');
    expect(broad.intent).toBe('search');
    expect(broad.hasExplicitCriteria).toBe(false);

    expect(parseRomanianPreferences('Compară opțiunile').intent).toBe('compare');
    expect(parseRomanianPreferences('Care este prețul corect?').intent).toBe('fair_price');
    expect(parseRomanianPreferences(AGENT_ERROR_TRIGGER).intent).toBe('error');
  });

  it('AC-CN-04-5: merges parsed preferences cleanly and clears incompatible price scales across mode switches', () => {
    const rentFilters = mergeParsedPreferences(BASE_FILTERS, {
      ...parseRomanianPreferences('2 camere de închiriat în Gheorgheni sub 650 euro'),
    });
    expect(rentFilters.mode).toBe('rent');
    expect(rentFilters.maxPrice).toBe(650);
    expect(rentFilters.neighborhoodId).toBe('gheorgheni');
    expect(rentFilters.rooms).toBe(2);

    const switchedToBuy = mergeParsedPreferences(
      rentFilters,
      parseRomanianPreferences('Caut de cumpărat'),
    );
    expect(switchedToBuy.mode).toBe('buy');
    expect(switchedToBuy.maxPrice).toBeNull();
    expect(switchedToBuy.neighborhoodId).toBe('gheorgheni');

    const inferredRentFromBudget = mergeParsedPreferences(
      BASE_FILTERS,
      parseRomanianPreferences('garsoniera zorilor sub 450 euro'),
    );
    expect(inferredRentFromBudget.mode).toBe('rent');
    expect(inferredRentFromBudget.maxPrice).toBe(450);
  });
});
