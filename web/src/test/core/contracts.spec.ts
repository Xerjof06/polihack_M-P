import { describe, expect, it } from 'vitest';
import neighborhoods from '@Datasets/cluj-neighborhoods.json';
import properties from '@Datasets/cluj-properties.json';

describe('CozyNest Cluj-Napoca Shared Datasets', () => {
  describe('Cluj Neighborhoods Dataset', () => {
    it('defines neighborhoods across Cluj-Napoca and other Romanian cities with pricing medians and development scores', () => {
      expect(Array.isArray(neighborhoods)).toBe(true);
      expect(neighborhoods.length).toBeGreaterThanOrEqual(6);

      const cities = new Set(neighborhoods.map(item => item.city));
      expect(cities.has('Cluj-Napoca')).toBe(true);
      expect(cities.size).toBeGreaterThanOrEqual(4);

      neighborhoods.forEach(item => {
        expect(item.id).toBeTruthy();
        expect(item.name).toBeTruthy();
        expect(item.city.trim().length).toBeGreaterThan(0);
        expect(item.avgRentPerSqm).toBeGreaterThan(0);
        expect(item.avgBuyPerSqm).toBeGreaterThan(0);
        expect(item.upcomingProjects.length).toBeGreaterThan(0);
      });
    });
  });

  describe('Cluj Properties Dataset', () => {
    it('defines 25-35 realistic rent and buy apartments with demo contrasts', () => {
      expect(Array.isArray(properties)).toBe(true);
      expect(properties.length).toBeGreaterThanOrEqual(25);
      expect(properties.some(p => p.mode === 'rent')).toBe(true);
      expect(properties.some(p => p.mode === 'buy')).toBe(true);
      expect(properties.some(p => p.vibeTags.includes('outdated-furniture'))).toBe(true);
      expect(properties.some(p => p.redFlags.length >= 2)).toBe(true);
    });
  });
});
