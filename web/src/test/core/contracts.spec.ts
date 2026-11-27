import { describe, expect, it } from 'vitest';
import carDataTelemetry from '@Datasets/cardata-telemetry.json';
import knowledgeBase from '@Datasets/bmw-knowledge-base.json';
import sampleResponse from '@Public/mocks/sample-response.json';
import type { CoreModels } from '@Core/models';

describe('Connected Services Doctor Contracts & MCP Datasets', () => {
  describe('AiAnalysisResponse Mock Contract (MCP + Ticket)', () => {
    const mock = sampleResponse as CoreModels.AiAnalysisResponse;

    it('has valid summary, risk level, actions, map points, MCP trace and dealer ticket', () => {
      expect(typeof mock.isFallback).toBe('boolean');
      expect(mock.summary.length).toBeGreaterThan(10);
      expect(['OPTIMAL', 'WARNING', 'CRITICAL']).toContain(mock.riskOrEfficiencyLevel);

      expect(mock.recommendedActions.length).toBeGreaterThan(0);
      mock.recommendedActions.forEach(action => {
        expect(action.title).toBeTruthy();
        expect(action.description).toBeTruthy();
        expect(['HIGH', 'MEDIUM', 'LOW']).toContain(action.priority);
      });

      expect(mock.mapPoints.length).toBeGreaterThan(0);
      mock.mapPoints.forEach(pt => {
        expect(pt.label).toBeTruthy();
        expect(pt.lat).toBeGreaterThanOrEqual(-90);
        expect(pt.lat).toBeLessThanOrEqual(90);
        expect(pt.lng).toBeGreaterThanOrEqual(-180);
        expect(pt.lng).toBeLessThanOrEqual(180);
        expect(['START', 'STATION', 'ALERT', 'DESTINATION']).toContain(pt.category);
      });

      expect(mock.mcpToolsExecuted.length).toBeGreaterThanOrEqual(3);
      mock.mcpToolsExecuted.forEach(tool => {
        expect(tool.toolName).toBeTruthy();
        expect(tool.resultSummary).toBeTruthy();
      });

      expect(mock.generatedTicket?.ticketId).toBeTruthy();
      expect(mock.generatedTicket?.rootCauseCategory).toBeTruthy();
      expect(mock.generatedTicket?.technicalPayload).toBeTruthy();
    });
  });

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
