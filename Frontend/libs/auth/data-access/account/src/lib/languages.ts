import {
  SUPPORTED_LANGUAGES,
  SupportedLanguage,
} from '#kb-agent/shared/util/i18n';

export const LANGUAGES = ['En', 'It', 'De', 'Es'] as const;
export type Language = (typeof LANGUAGES)[number];

const API_LANGUAGES = {
  en: 'En',
  it: 'It',
  de: 'De',
  es: 'Es',
} as const satisfies Record<SupportedLanguage, Language>;

const UI_LANGUAGES = {
  En: 'en',
  It: 'it',
  De: 'de',
  Es: 'es',
} as const satisfies Record<Language, SupportedLanguage>;

const FALLBACK_API_LANGUAGE: Language = 'En';

/**
 * Converts the language of the UI into the language of an account.
 *
 * @param uiLanguage The current language of the UI, if any.
 * @returns The matching account language, or English when the UI language is not supported.
 */
export function toApiLanguage(uiLanguage: string | null): Language {
  const supported = SUPPORTED_LANGUAGES.find(
    (language) => language === uiLanguage,
  );
  return supported === undefined
    ? FALLBACK_API_LANGUAGE
    : API_LANGUAGES[supported];
}

/**
 * Converts the language of an account into the language of the UI.
 *
 * @param language The language of the account.
 * @returns The matching UI language.
 */
export function toUiLanguage(language: Language): SupportedLanguage {
  return UI_LANGUAGES[language];
}
