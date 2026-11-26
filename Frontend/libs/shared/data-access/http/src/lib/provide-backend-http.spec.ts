import { HttpClient, HttpXsrfTokenExtractor } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from './api-problem.error';
import { provideBackendHttp } from './provide-backend-http';

const URL = '/api/internal/account/logout';

describe('provideBackendHttp', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideBackendHttp(),
        provideHttpClientTesting(),
        provideTranslateService(),
        {
          provide: HttpXsrfTokenExtractor,
          useValue: { getToken: () => 'antiforgery-token' },
        },
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the antiforgery token in the header the backend expects', () => {
    void firstValueFrom(httpClient.post(URL, {}));

    expect(http.expectOne(URL).request.headers.get('X-XSRF-TOKEN')).toBe(
      'antiforgery-token',
    );
  });

  it('turns backend problems into problem errors', async () => {
    const response = firstValueFrom(httpClient.post(URL, {}));
    http.expectOne(URL).flush(
      {
        status: 403,
        title: 'The operation is not allowed.',
        detail: 'The security token of the request is missing or expired.',
        code: 'common.antiforgery_invalid',
      },
      { status: 403, statusText: 'Forbidden' },
    );

    await expect(response).rejects.toBeInstanceOf(ApiProblemError);
  });
});
