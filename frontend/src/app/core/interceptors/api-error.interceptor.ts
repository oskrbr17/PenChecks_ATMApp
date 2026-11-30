import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { ProblemDetails } from '../models/atm.models';

export class ApiError extends Error {
  constructor(
    message: string,
    readonly code?: string,
    readonly status?: number,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

export const apiErrorInterceptor: HttpInterceptorFn = (req, next) =>
  next(req).pipe(
    catchError((error: unknown) => {
      if (error instanceof HttpErrorResponse) {
        const problem = (error.error ?? null) as ProblemDetails | null;
        const message =
          problem?.detail ??
          (error.status === 0 ? 'Cannot reach the server. Is the API running?' : `Request failed (${error.status}).`);
        return throwError(() => new ApiError(message, problem?.code, error.status));
      }
      return throwError(() => error);
    }),
  );
