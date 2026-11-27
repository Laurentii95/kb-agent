import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import { TitleStrategy } from '@angular/router';
import { HttpErrorReporter } from '#kb-agent/shared/data-access/http';
import { ToastErrorReporter } from './toast-error-reporter';
import { TranslatedTitleStrategy } from './translated-title.strategy';

/**
 * Provides the services of the application shell: failed requests are reported in toasts, and the browser tab shows
 * the translated title of the current page.
 *
 * @returns The providers to add to the application configuration.
 */
export function provideShell(): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: HttpErrorReporter, useClass: ToastErrorReporter },
    { provide: TitleStrategy, useClass: TranslatedTitleStrategy },
  ]);
}
