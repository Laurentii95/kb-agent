import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { ApplicationInitStatus, DOCUMENT } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { PREFERRED_LANGUAGE } from './preferred-language';
import { provideI18n } from './provide-i18n';

const TRANSLATIONS: Record<string, Record<string, string>> = {
  en: { greeting: 'Hello' },
  it: { greeting: 'Ciao' },
  de: { greeting: 'Hallo' },
};

function flushTranslationRequests(http: HttpTestingController): void {
  for (const request of http.match((req) => req.url.startsWith('i18n/'))) {
    const language = request.request.url
      .replace('i18n/', '')
      .replace('.json', '');
    request.flush(TRANSLATIONS[language] ?? {});
  }
}

describe('provideI18n', () => {
  beforeEach(() => {
    vi.spyOn(navigator, 'languages', 'get').mockReturnValue(['it-IT', 'en']);
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideI18n(),
      ],
    });
  });

  afterEach(() => vi.restoreAllMocks());

  async function initialize(): Promise<HttpTestingController> {
    const http = TestBed.inject(HttpTestingController);
    const initialization = TestBed.inject(ApplicationInitStatus).donePromise;
    flushTranslationRequests(http);
    await initialization;
    return http;
  }

  it('starts in the browser language and loads its translations', async () => {
    await initialize();

    const translateService = TestBed.inject(TranslateService);
    expect(translateService.getCurrentLang()).toBe('it');
    expect(translateService.instant('greeting')).toBe('Ciao');
    expect(TestBed.inject(DOCUMENT).documentElement.lang).toBe('it');
  });

  it('starts in the language the user chose earlier', async () => {
    TestBed.overrideProvider(PREFERRED_LANGUAGE, { useValue: () => 'de' });

    await initialize();

    expect(TestBed.inject(TranslateService).getCurrentLang()).toBe('de');
  });

  it('updates the document language when the language changes', async () => {
    const http = await initialize();
    const translateService = TestBed.inject(TranslateService);

    const switching = firstValueFrom(translateService.use('de'));
    flushTranslationRequests(http);
    await switching;

    expect(translateService.instant('greeting')).toBe('Hallo');
    expect(TestBed.inject(DOCUMENT).documentElement.lang).toBe('de');
  });
});
