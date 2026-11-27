import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { HttpActivityFacade } from './http-activity.facade';

/**
 * Counts every request as pending while it runs, for {@link HttpActivityFacade}.
 *
 * @param request The outgoing request.
 * @param next The rest of the chain.
 * @returns The response to the request.
 */
export const httpActivityInterceptor: HttpInterceptorFn = (request, next) =>
  inject(HttpActivityFacade).track(next(request));
