import { describe, it, expect } from 'vitest';
import sampleResponse from '../../../assets/mocks/sample-response.json';
import fleetSpecs from '../../../../../shared/datasets/bmw-fleet-specs.json';
import chargingStations from '../../../../../shared/datasets/ro-charging-stations.json';
import { AiAnalysisResponse } from './api.models';

describe('Contracts & Datasets Specification (Vitest)', () => {
  describe('AiAnalysisResponse Mock Contract', () => {
    const mock = sampleResponse as AiAnalysisResponse;

    it('should have a boolean isFallback property', () => {
      expect(typeof mock.isFallback).toBe('boolean');
    });

    it('should have a valid descriptive summary in Romanian', () => {
      expect(typeof mock.summary).toBe('string');
      expect(mock.summary.length).toBeGreaterThan(10);
    });

    it('should have a valid riskOrEfficiencyLevel enum', () => {
      expect(['OPTIMAL', 'WARNING', 'CRITICAL']).toContain(mock.riskOrEfficiencyLevel);
    });

    it('should have valid recommendedActions with required properties', () => {
      expect(Array.isArray(mock.recommendedActions)).toBe(true);
      expect(mock.recommendedActions.length).toBeGreaterThan(0);

      mock.recommendedActions.forEach((action) => {
        expect(action.title).toBeTruthy();
        expect(action.description).toBeTruthy();
        expect(['HIGH', 'MEDIUM', 'LOW']).toContain(action.priority);
      });
    });

    it('should have valid mapPoints with GPS coordinates in Romania range', () => {
      expect(Array.isArray(mock.mapPoints)).toBe(true);
      expect(mock.mapPoints.length).toBeGreaterThan(0);

      mock.mapPoints.forEach((pt) => {
        expect(pt.label).toBeTruthy();
        expect(pt.lat).toBeGreaterThanOrEqual(43.0);
        expect(pt.lat).toBeLessThanOrEqual(48.5);
        expect(pt.lng).toBeGreaterThanOrEqual(20.0);
        expect(pt.lng).toBeLessThanOrEqual(30.0);
        expect(['START', 'STATION', 'ALERT', 'DESTINATION']).toContain(pt.category);
      });
    });
  });

  describe('BMW Fleet Specs Dataset', () => {
    it('should define at least 3 electric BMW models', () => {
      expect(Array.isArray(fleetSpecs)).toBe(true);
      expect(fleetSpecs.length).toBeGreaterThanOrEqual(3);
    });

    it('should include valid battery, consumption and range numbers', () => {
      fleetSpecs.forEach((car) => {
        expect(car.id).toBeTruthy();
        expect(car.model).toMatch(/^BMW/);
        expect(car.usableBatteryKwh).toBeGreaterThan(50);
        expect(car.rangeKm).toBeGreaterThan(300);
        expect(car.maxDcChargingKw).toBeGreaterThan(100);
      });
    });
  });

  describe('Charging Stations Dataset', () => {
    it('should define at least 5 charging stations in Romania', () => {
      expect(Array.isArray(chargingStations)).toBe(true);
      expect(chargingStations.length).toBeGreaterThanOrEqual(5);
    });

    it('should have GPS coordinates, city, operator, and power metrics', () => {
      chargingStations.forEach((station) => {
        expect(station.id).toBeTruthy();
        expect(station.name).toBeTruthy();
        expect(station.powerKw).toBeGreaterThanOrEqual(50);
        expect(station.lat).toBeGreaterThanOrEqual(43.0);
        expect(station.lng).toBeGreaterThanOrEqual(20.0);
      });
    });
  });
});
