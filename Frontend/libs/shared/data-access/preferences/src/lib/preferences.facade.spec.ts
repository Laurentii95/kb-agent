import { DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { PreferencesFacade } from './preferences.facade';

const STORAGE_KEY = 'kb-agent.preferences';

function createFacade(): PreferencesFacade {
  TestBed.configureTestingModule({
    providers: [provideTranslateService({ lang: 'en' })],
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

  it('switches the theme and keeps the choice', () => {
    const facade = createFacade();

    facade.setTheme('light');
    TestBed.tick();

    expect(colorScheme()).toBe('light');
    expect(JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '{}')).toEqual({
      theme: 'light',
    });
  });

  it('switches the language and keeps the choice with the theme', async () => {
    const facade = createFacade();
    facade.setTheme('dark');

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
});
