import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, throwError } from 'rxjs';
import { toApiProblemError } from './api-problem.error';

/**
 * Turns the problem responses of the backend into {@link ApiProblemError}s.
 *
 * @param request The outgoing request.
 * @param next The rest of the chain.
 * @returns The response, or the error converted to a problem error when the backend answered with a problem.
 */
export const problemInterceptor: HttpInterceptorFn = (request, next) =>
  next(request).pipe(
    catchError((error: Error | HttpErrorResponse) =>
      throwError(() => toApiProblemError(error)),
    ),
  );
