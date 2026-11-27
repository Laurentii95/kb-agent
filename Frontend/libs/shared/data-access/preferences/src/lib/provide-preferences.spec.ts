import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { PREFERRED_LANGUAGE } from '#kb-agent/shared/util/i18n';
import { providePreferences } from './provide-preferences';

const STORAGE_KEY = 'kb-agent.preferences';

function preferredLanguage(): string | null {
  TestBed.configureTestingModule({
    providers: [provideTranslateService(), providePreferences()],
  });
  return TestBed.inject(PREFERRED_LANGUAGE)();
}

describe('providePreferences', () => {
  beforeEach(() => localStorage.clear());

  it('offers the language chosen in an earlier visit', () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ language: 'es' }));

    expect(preferredLanguage()).toBe('es');
  });

  it('offers no language when none was chosen', () => {
    expect(preferredLanguage()).toBeNull();
  });

  it('offers no language when the stored value is not valid', () => {
    localStorage.setItem(STORAGE_KEY, 'not json');

    expect(preferredLanguage()).toBeNull();
  });
});
