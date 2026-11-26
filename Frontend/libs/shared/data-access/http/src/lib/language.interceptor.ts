import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';

const ACCEPT_LANGUAGE = 'Accept-Language';
const API_PREFIX = '/api/';

/**
 * Sends the current language of the UI to the backend, so it answers with texts in the same language; other requests,
 * such as those loading the translation files, are left untouched.
 *
 * @param request The outgoing request.
 * @param next The rest of the chain.
 * @returns The response to the request, sent with the current language when it goes to the backend and a language is set.
 */
export const languageInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(API_PREFIX)) {
    return next(request);
  }
  const language = inject(TranslateService).getCurrentLang();
  return next(
    language
      ? request.clone({ setHeaders: { [ACCEPT_LANGUAGE]: language } })
      : request,
  );
};
