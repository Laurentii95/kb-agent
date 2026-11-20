export const SUPPORTED_LANGUAGES = ['en', 'it', 'de', 'es'] as const;
export type SupportedLanguage = (typeof SUPPORTED_LANGUAGES)[number];

export const FALLBACK_LANGUAGE: SupportedLanguage = 'en';

function isSupportedLanguage(language: string): language is SupportedLanguage {
  return SUPPORTED_LANGUAGES.some((supported) => supported === language);
}

/**
 * Chooses the language to start with from the browser preferences.
 * @param browserLanguages The browser languages in order of preference (e.g. `navigator.languages`).
 * @returns The first supported language, ignoring regional variants (`de-CH` → `de`), or the fallback language.
 */
export function initialLanguage(
  browserLanguages: readonly string[],
): SupportedLanguage {
  const supported = browserLanguages
    .map((language) => language.split('-')[0].toLowerCase())
    .find(isSupportedLanguage);
  return supported ?? FALLBACK_LANGUAGE;
}
