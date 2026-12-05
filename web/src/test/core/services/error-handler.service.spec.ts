import { HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { beforeEach, describe, expect, it } from 'vitest';
import { CoreConstants } from '@Core/constants';
import { CnErrorHandlerService } from '@Core/services/error-handler.service';

describe('CnErrorHandlerService', () => {
  let service: CnErrorHandlerService;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(CnErrorHandlerService);
  });

  it('maps coded 422 application/problem+json refusals to localized messages', () => {
    const error = new HttpErrorResponse({
      status: 422,
      headers: new HttpHeaders({ 'Content-Type': 'application/problem+json; charset=utf-8' }),
      error: { status: 422, code: 'property-not-found' },
    });

    expect(service.readErrorCode(error)).toBe('property-not-found');
    expect(service.handleError(error)).toBe(
      CoreConstants.ERROR_CODE_MESSAGES['property-not-found'],
    );
  });

  it('maps coded 400 invalid-request problem+json responses', () => {
    const error = new HttpErrorResponse({
      status: 400,
      headers: new HttpHeaders({ 'Content-Type': 'application/problem+json' }),
      error: { status: 400, code: 'invalid-request', errors: { messageToOwner: ['required'] } },
    });

    expect(service.handleError(error)).toBe(CoreConstants.ERROR_CODE_MESSAGES['invalid-request']);
  });

  it('falls back to general message for unknown codes, 500s or non-problem media types', () => {
    const nonProblem = new HttpErrorResponse({
      status: 422,
      headers: new HttpHeaders({ 'Content-Type': 'application/json' }),
      error: { status: 422, code: 'property-not-found' },
    });
    const serverFailure = new HttpErrorResponse({ status: 500, error: null });

    expect(service.handleError(nonProblem)).toBe(CoreConstants.GENERAL_ERROR_MESSAGE);
    expect(service.handleError(serverFailure)).toBe(CoreConstants.GENERAL_ERROR_MESSAGE);
    expect(service.handleError(new Error('unexpected'))).toBe(CoreConstants.GENERAL_ERROR_MESSAGE);
  });
});
