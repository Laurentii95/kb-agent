import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { languageInterceptor } from './language.interceptor';

const URL = '/api/internal/info';

describe('languageInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([languageInterceptor])),
        provideHttpClientTesting(),
        provideTranslateService(),
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the current language of the UI', async () => {
    await firstValueFrom(TestBed.inject(TranslateService).use('it'));

    void firstValueFrom(httpClient.get(URL));

    expect(http.expectOne(URL).request.headers.get('Accept-Language')).toBe(
      'it',
    );
  });

  it('leaves requests outside the backend untouched', async () => {
    await firstValueFrom(TestBed.inject(TranslateService).use('it'));

    void firstValueFrom(httpClient.get('i18n/it.json'));

    expect(
      http.expectOne('i18n/it.json').request.headers.has('Accept-Language'),
    ).toBe(false);
  });

  it('sends no language before one is chosen', () => {
    void firstValueFrom(httpClient.get(URL));

    expect(http.expectOne(URL).request.headers.has('Accept-Language')).toBe(
      false,
    );
  });
});
