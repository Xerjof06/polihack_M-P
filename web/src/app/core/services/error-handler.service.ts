import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { CoreConstants } from '@Core/constants';
import type { CoreModels } from '@Core/models';

@Injectable({ providedIn: 'root' })
export class BmwErrorHandlerService {
  public handleError(error: unknown): string {
    const code = this.readErrorCode(error);
    const message = code === null ? null : (CoreConstants.ERROR_CODE_MESSAGES[code] ?? null);

    return message ?? CoreConstants.GENERAL_ERROR_MESSAGE;
  }

  public readErrorCode(error: unknown): string | null {
    if (!this.isProblemRefusal(error)) {
      return null;
    }

    const body: unknown = error.error;

    if (typeof body !== 'object' || body === null) {
      return null;
    }

    const { code }: Partial<Record<keyof CoreModels.CodedRefusal, unknown>> = body;

    return typeof code === 'string' && CoreConstants.ERROR_CODE_PATTERN.test(code) ? code : null;
  }

  private isProblemRefusal(error: unknown): error is HttpErrorResponse {
    return (
      error instanceof HttpErrorResponse &&
      (error.status === HttpStatusCode.UnprocessableEntity ||
        error.status === HttpStatusCode.BadRequest) &&
      this.isProblemJson(error)
    );
  }

  private isProblemJson(error: HttpErrorResponse): boolean {
    const contentType = error.headers.get(CoreConstants.CONTENT_TYPE_HEADER) ?? '';
    const mediaType = contentType.split(';')[0] ?? '';

    return mediaType.trim().toLowerCase() === CoreConstants.PROBLEM_JSON_MEDIA_TYPE;
  }
}
