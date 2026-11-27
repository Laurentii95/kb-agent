import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import { HttpErrorReporter } from '#kb-agent/shared/data-access/http';
import { ToastErrorReporter } from './toast-error-reporter';

/**
 * Provides the services of the application shell: failed requests are reported in toasts.
 *
 * @returns The providers to add to the application configuration.
 */
export function provideShell(): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: HttpErrorReporter, useClass: ToastErrorReporter },
  ]);
}
