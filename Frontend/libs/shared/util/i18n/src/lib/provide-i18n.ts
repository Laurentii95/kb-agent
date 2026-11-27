import { registerLocaleData } from '@angular/common';
import localeDe from '@angular/common/locales/de';
import localeEs from '@angular/common/locales/es';
import localeIt from '@angular/common/locales/it';
import {
  DOCUMENT,
  EnvironmentProviders,
  inject,
  makeEnvironmentProviders,
  provideAppInitializer,
} from '@angular/core';
import {
  MissingTranslationHandler,
  MissingTranslationHandlerParams,
  provideTranslateService,
  TranslateService,
} from '@ngx-translate/core';
import { provideTranslateHttpLoader } from '@ngx-translate/http-loader';
import { firstValueFrom } from 'rxjs';
import { FALLBACK_LANGUAGE, initialLanguage } from './languages';
import { PREFERRED_LANGUAGE } from './preferred-language';

const TRANSLATIONS_PATH = 'i18n/';
const TRANSLATIONS_EXTENSION = '.json';

class ReportingMissingTranslationHandler implements MissingTranslationHandler {
  public handle(params: MissingTranslationHandlerParams): string {
    console.error(`Missing translation key: ${params.key}`);
    return params.key;
  }
}

/**
 * Provides runtime translations: loads the JSON translation files, starts in the language the user chose earlier
 * ({@link PREFERRED_LANGUAGE}) or else in the browser language when supported,
 * keeps `<html lang>` in sync with the current language and registers the locale data used by the pipes.
 *
 * @returns The providers to add to the application configuration; they need `provideHttpClient()`.
 */
export function provideI18n(): EnvironmentProviders {
  return makeEnvironmentProviders([
    provideTranslateService({
      loader: provideTranslateHttpLoader({
        prefix: TRANSLATIONS_PATH,
        suffix: TRANSLATIONS_EXTENSION,
      }),
      fallbackLang: FALLBACK_LANGUAGE,
      missingTranslationHandler: ReportingMissingTranslationHandler,
    }),
    provideAppInitializer(() => {
      registerLocaleData(localeIt);
      registerLocaleData(localeDe);
      registerLocaleData(localeEs);

      const translateService = inject(TranslateService);
      const document = inject(DOCUMENT);
      translateService.onLangChange.subscribe(
        ({ lang }) => (document.documentElement.lang = lang),
      );

      const preferredLanguage =
        inject(PREFERRED_LANGUAGE, { optional: true })?.() ?? null;
      const browserLanguages = document.defaultView?.navigator.languages ?? [];
      return firstValueFrom(
        translateService.use(
          preferredLanguage ?? initialLanguage(browserLanguages),
        ),
      );
    }),
  ]);
}
