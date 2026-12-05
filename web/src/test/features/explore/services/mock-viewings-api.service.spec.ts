import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CnMockViewingsApiService } from '@App/features/explore/services/mock-viewings-api.service';
import { CnErrorHandlerService } from '@Core/services/error-handler.service';
import { CnBaseMockApiService, MOCK_LATENCY_MS } from '@Core/services/mocks/base-mock-api.service';

describe('CnMockViewingsApiService', () => {
  let service: CnMockViewingsApiService;
  let errorHandler: CnErrorHandlerService;

  beforeEach(() => {
    vi.useFakeTimers();
    TestBed.configureTestingModule({
      providers: [CnMockViewingsApiService],
    });
    service = TestBed.inject(CnMockViewingsApiService);
    errorHandler = TestBed.inject(CnErrorHandlerService);
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('AC-CN-01-8: persists created viewings in memory with status confirmed and returns them via getViewings', async () => {
    expect(service).toBeInstanceOf(CnBaseMockApiService);

    const initialPromise = firstValueFrom(service.getViewings());
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    expect(await initialPromise).toEqual([]);

    const createPromise = firstValueFrom(
      service.createViewing({
        propertyId: 'prop-cj-29',
        userId: 'home-seeker-cluj',
        proposedDateTime: '2026-12-08T17:00:00.000Z',
        proposedPrice: 630,
        messageToOwner: 'Bună ziua! Doresc să programăm o vizionare.',
      }),
    );
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    const created = await createPromise;

    expect(created.id).toBeTruthy();
    expect(created.propertyId).toBe('prop-cj-29');
    expect(created.propertyTitle).toBe('Apartament 2 camere, Str. Napoca');
    expect(created.status).toBe('confirmed');
    expect(created.proposedPrice).toBe(630);

    const listPromise = firstValueFrom(service.getViewings());
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    const persisted = await listPromise;

    expect(persisted.length).toBe(1);
    expect(persisted[0]).toEqual(created);
  });

  it('AC-CN-01-8: fails asynchronously with property-not-found when creating a viewing for an unknown property', async () => {
    let capturedError: unknown = null;

    const sub = service
      .createViewing({
        propertyId: 'prop-missing',
        userId: 'home-seeker-cluj',
        proposedDateTime: '2026-12-08T17:00:00.000Z',
        proposedPrice: null,
        messageToOwner: 'Solicitare test.',
      })
      .subscribe({
        error: (err: unknown) => {
          capturedError = err;
        },
      });

    expect(capturedError).toBeNull();
    await vi.advanceTimersByTimeAsync(MOCK_LATENCY_MS);
    sub.unsubscribe();

    expect(capturedError).toBeInstanceOf(HttpErrorResponse);
    expect(errorHandler.readErrorCode(capturedError)).toBe('property-not-found');
  });
});
