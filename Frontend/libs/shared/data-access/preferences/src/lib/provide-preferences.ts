import {
  DOCUMENT,
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';
import { PREFERRED_LANGUAGE } from '#kb-agent/shared/util/i18n';
import { PreferencesFacade } from './preferences.facade';
import { readPreferences } from './stored-preferences';

/**
 * Provides the display preferences of the user: the chosen theme applies from the start, and the chosen language is
 * the first one loaded.
 *
 * @returns The providers to add to the application configuration, next to `provideI18n()`.
 */
export function providePreferences(): EnvironmentProviders {
  return makeEnvironmentProviders([
    {
      provide: PREFERRED_LANGUAGE,
      useFactory: () => {
        const storage = inject(DOCUMENT).defaultView?.localStorage;
        return () => readPreferences(storage).language ?? null;
      },
    },
    provideAppInitializer(() => {
      inject(PreferencesFacade);
    }),
  ]);
}
