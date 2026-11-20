import german from '../../i18n/de.json';
import english from '../../i18n/en.json';
import spanish from '../../i18n/es.json';
import italian from '../../i18n/it.json';
import { SUPPORTED_LANGUAGES, SupportedLanguage } from './languages';

interface TranslationTree {
  [key: string]: string | TranslationTree;
}

const TRANSLATIONS: Record<SupportedLanguage, TranslationTree> = {
  en: english,
  it: italian,
  de: german,
  es: spanish,
};

function keysOf(tree: TranslationTree, prefix = ''): string[] {
  return Object.entries(tree).flatMap(([key, value]) =>
    typeof value === 'string'
      ? [`${prefix}${key}`]
      : keysOf(value, `${prefix}${key}.`),
  );
}

describe('translation files', () => {
  const englishKeys = keysOf(TRANSLATIONS.en).sort();

  it.each(SUPPORTED_LANGUAGES)(
    '%s has exactly the keys of the English source',
    (language) => {
      expect(keysOf(TRANSLATIONS[language]).sort()).toEqual(englishKeys);
    },
  );
});
