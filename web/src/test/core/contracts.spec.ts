import { describe, expect, it } from 'vitest';
import knowledgeBase from '@Datasets/bmw-knowledge-base.json';
import carDataTelemetry from '@Datasets/cardata-telemetry.json';

describe('Connected Services Doctor Shared Datasets', () => {
  describe('BMW CarData Telemetry Dataset', () => {
    it('defines 3 simulated BMW CarData vehicle profiles with EU Data Act 50/24h quota', () => {
      expect(Array.isArray(carDataTelemetry)).toBe(true);
      expect(carDataTelemetry.length).toBe(3);

      carDataTelemetry.forEach(vehicle => {
        expect(vehicle.id).toBeTruthy();
        expect(vehicle.model).toMatch(/^BMW/);
        expect(vehicle.osVersion).toBeTruthy();
        expect(vehicle.country).toBeTruthy();
        expect(typeof vehicle.lastSyncHoursAgo).toBe('number');
        expect(vehicle.carDataQuotaLimit).toBe(50);
      });
    });
  });

  describe('BMW Knowledge Base RAG Dataset', () => {
    it('defines at least 4 documented ConnectedDrive & Release Notes cases', () => {
      expect(Array.isArray(knowledgeBase)).toBe(true);
      expect(knowledgeBase.length).toBeGreaterThanOrEqual(4);

      knowledgeBase.forEach(item => {
        expect(item.id).toBeTruthy();
        expect(item.title).toBeTruthy();
        expect(item.category).toBeTruthy();
        expect(item.rootCause).toBeTruthy();
        expect(item.resolutionSteps.length).toBeGreaterThan(0);
      });
    });
  });
});
