import { HttpInterceptorFn } from '@angular/common/http';
import { inject, Injector } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { ApiProblemError } from './api-problem.error';
import { HttpErrorReporter } from './http-error-reporter';

const API_PREFIX = '/api/';

/**
 * Reports every failed backend request through the {@link HttpErrorReporter}, except validation problems with field
 * errors, which the forms show under their fields; the error still reaches the caller. The reporter is looked up only
 * when a request fails, so it may itself depend on services that send requests.
 *
 * @param request The outgoing request.
 * @param next The rest of the chain.
 * @returns The response, or the error after it has been reported.
 */
export const errorReportInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(API_PREFIX)) {
    return next(request);
  }
  const injector = inject(Injector);
  return next(request).pipe(
    catchError((error: Error) => {
      if (!hasFieldErrors(error)) {
        injector.get(HttpErrorReporter, null)?.report(error);
      }
      return throwError(() => error);
    }),
  );
};

function hasFieldErrors(error: Error): boolean {
  return (
    error instanceof ApiProblemError &&
    Object.keys(error.fieldErrors).length > 0
  );
}
