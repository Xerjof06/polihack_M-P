import { HttpErrorResponse, HttpHeaders, HttpStatusCode } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, of, throwError, timer } from 'rxjs';
import { delay, switchMap } from 'rxjs/operators';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';

export const MOCK_LATENCY_MS = 200;

@Injectable()
export abstract class CnBaseMockApiService {
  protected readonly latencyMs = MOCK_LATENCY_MS;

  protected respond<T>(value: T): Observable<T> {
    return of(value).pipe(delay(this.latencyMs));
  }

  protected deferResponse<T>(factory: () => Observable<T>): Observable<T> {
    return timer(this.latencyMs).pipe(switchMap(factory));
  }

  protected failWithProblem(
    code: string,
    status: HttpStatusCode = HttpStatusCode.UnprocessableEntity,
    errors?: Record<string, readonly string[]>,
  ): Observable<never> {
    const body: CoreModels.CodedRefusal =
      errors === undefined ? { status, code } : { status, code, errors };

    return throwError(
      () =>
        new HttpErrorResponse({
          status,
          statusText: status === HttpStatusCode.BadRequest ? 'Bad Request' : 'Unprocessable Entity',
          headers: new HttpHeaders({
            [CoreConstants.CONTENT_TYPE_HEADER]: `${CoreConstants.PROBLEM_JSON_MEDIA_TYPE}; charset=utf-8`,
          }),
          error: body,
        }),
    );
  }

  protected failWithNetworkError(url: string): Observable<never> {
    return throwError(
      () =>
        new HttpErrorResponse({
          status: 0,
          statusText: 'Unknown Error',
          url,
          error: new Error('Simulated network failure'),
        }),
    );
  }
}
