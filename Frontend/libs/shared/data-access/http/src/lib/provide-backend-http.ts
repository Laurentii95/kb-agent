import {
  provideHttpClient,
  withInterceptors,
  withXsrfConfiguration,
} from '@angular/common/http';
import { EnvironmentProviders } from '@angular/core';
import { errorReportInterceptor } from './error-report.interceptor';
import { httpActivityInterceptor } from './http-activity.interceptor';
import { languageInterceptor } from './language.interceptor';
import { problemInterceptor } from './problem.interceptor';

const XSRF_COOKIE_NAME = '__Host-XSRF-TOKEN';
const XSRF_HEADER_NAME = 'X-XSRF-TOKEN';

/**
 * Provides the HTTP client of the backend: it sends back the antiforgery token the backend issued and the current
 * language of the UI, counts the pending requests, turns problem responses into {@link ApiProblemError}s and reports
 * failures through the {@link HttpErrorReporter}, when the application provides one.
 *
 * @returns The providers to add to the application configuration, in place of `provideHttpClient()`.
 */
export function provideBackendHttp(): EnvironmentProviders {
  return provideHttpClient(
    withXsrfConfiguration({
      cookieName: XSRF_COOKIE_NAME,
      headerName: XSRF_HEADER_NAME,
    }),
    withInterceptors([
      languageInterceptor,
      httpActivityInterceptor,
      errorReportInterceptor,
      problemInterceptor,
    ]),
  );
}
