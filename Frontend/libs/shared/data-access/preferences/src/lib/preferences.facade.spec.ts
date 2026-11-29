import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { PreferencesFacade } from './preferences.facade';
import { PreferencesStore, SavedPreferences } from './preferences-store';

const STORAGE_KEY = 'kb-agent.preferences';

class FakePreferencesStore extends PreferencesStore {
  public readonly saved: SavedPreferences[] = [];

  public save(preferences: SavedPreferences): Promise<void> {
    this.saved.push(preferences);
    return Promise.resolve();
  }
}

function createFacade(store?: PreferencesStore): PreferencesFacade {
  TestBed.configureTestingModule({
    providers: [
      provideTranslateService({ lang: 'en' }),
      store === undefined ? [] : { provide: PreferencesStore, useValue: store },
    ],
  });
  const facade = TestBed.inject(PreferencesFacade);
  TestBed.tick();
  return facade;
}

function createFacadeAgain(): PreferencesFacade {
  TestBed.resetTestingModule();
  return createFacade();
}

function colorScheme(): string {
  return TestBed.inject(DOCUMENT).documentElement.style.colorScheme;
}

describe('PreferencesFacade', () => {
  beforeEach(() => localStorage.clear());

  afterEach(() =>
    TestBed.inject(DOCUMENT).documentElement.style.removeProperty(
      'color-scheme',
    ),
  );

  it('follows the system theme when nothing was chosen', () => {
    const facade = createFacade();

    expect(facade.theme()).toBe('system');
    expect(colorScheme()).toBe('');
  });

  it('applies the theme chosen in an earlier visit', () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ theme: 'dark' }));

    const facade = createFacade();

    expect(facade.theme()).toBe('dark');
    expect(colorScheme()).toBe('dark');
  });

  it('ignores stored preferences it does not recognize', () => {
    localStorage.setItem(STORAGE_KEY, JSON.stringify({ theme: 'sepia' }));

    expect(createFacade().theme()).toBe('system');
  });

  it('switches the theme and keeps the choice', async () => {
    const facade = createFacade();

    await facade.setTheme('light');
    TestBed.tick();

    expect(colorScheme()).toBe('light');
    expect(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}')).toEqual({
      theme: 'light',
    });
  });

  it('switches the language and keeps the choice with the theme', async () => {
    const facade = createFacade();
    await facade.setTheme('dark');

    await facade.setLanguage('it');

    expect(TestBed.inject(TranslateService).getCurrentLang()).toBe('it');
    expect(facade.language()).toBe('it');
    expect(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}')).toEqual({
      theme: 'dark',
      language: 'it',
    });
  });

  it('keeps the sidebar expanded until the user collapses it', () => {
    const facade = createFacade();
    expect(facade.sidebarCollapsed()).toBe(false);

    facade.setSidebarCollapsed(true);

    expect(facade.sidebarCollapsed()).toBe(true);
    expect(createFacadeAgain().sidebarCollapsed()).toBe(true);
  });

  it('switches to the theme and the language of the profile', async () => {
    const facade = createFacade();

    await facade.applyProfile('dark', 'de');
    TestBed.tick();

    expect(facade.theme()).toBe('dark');
    expect(facade.language()).toBe('de');
    expect(colorScheme()).toBe('dark');
  });

  it('saves the choices in the profile while a user is signed in', async () => {
    const store = new FakePreferencesStore();
    const facade = createFacade(store);
    await facade.applyProfile('light', 'it');

    await facade.setTheme('dark');
    await facade.setLanguage('es');

    expect(store.saved).toEqual([
      { theme: 'dark', language: 'it' },
      { theme: 'dark', language: 'es' },
    ]);
  });

  it('keeps the choices only in the browser once nobody is signed in', async () => {
    const store = new FakePreferencesStore();
    const facade = createFacade(store);
    await facade.applyProfile('light', 'it');
    facade.forgetProfile();

    await facade.setTheme('dark');

    expect(store.saved).toEqual([]);
  });
});
