import {
  provideHttpClient,
  withInterceptors,
  withXsrfConfiguration,
} from '@angular/common/http';
import { EnvironmentProviders } from '@angular/core';
import { languageInterceptor } from './language.interceptor';
import { problemInterceptor } from './problem.interceptor';

const XSRF_COOKIE_NAME = '__Host-XSRF-TOKEN';
const XSRF_HEADER_NAME = 'X-XSRF-TOKEN';

/**
 * Provides the HTTP client of the backend: it sends back the antiforgery token the backend issued and the current
 * language of the UI, and turns problem responses into {@link ApiProblemError}s.
 *
 * @returns The providers to add to the application configuration, in place of `provideHttpClient()`.
 */
export function provideBackendHttp(): EnvironmentProviders {
  return provideHttpClient(
    withXsrfConfiguration({
      cookieName: XSRF_COOKIE_NAME,
      headerName: XSRF_HEADER_NAME,
    }),
    withInterceptors([languageInterceptor, problemInterceptor]),
  );
}
