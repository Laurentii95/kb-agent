import { initialLanguage } from './languages';

describe('initialLanguage', () => {
  it('returns the first supported browser language', () => {
    expect(initialLanguage(['fr-FR', 'it-IT', 'en'])).toBe('it');
  });

  it('ignores the regional variant', () => {
    expect(initialLanguage(['de-CH'])).toBe('de');
  });

  it('falls back to English when no browser language is supported', () => {
    expect(initialLanguage(['fr', 'pt-BR'])).toBe('en');
  });

  it('falls back to English when the browser gives no language', () => {
    expect(initialLanguage([])).toBe('en');
  });
});
