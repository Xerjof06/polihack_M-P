import { HttpEvent, HttpHandlerFn, HttpRequest, HttpResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable } from 'rxjs';
import { tap } from 'rxjs/operators';
import { CoreConstants } from '@Core/constants';
import { BmwDataModeService } from '@Core/services/data-mode.service';

export function correlationIdInterceptor(
  request: HttpRequest<unknown>,
  next: HttpHandlerFn,
): Observable<HttpEvent<unknown>> {
  const dataMode = inject(BmwDataModeService);

  return next(request).pipe(
    tap(event => {
      if (event instanceof HttpResponse) {
        dataMode.recordCorrelationId(event.headers.get(CoreConstants.CORRELATION_ID_HEADER));
      }
    }),
  );
}
