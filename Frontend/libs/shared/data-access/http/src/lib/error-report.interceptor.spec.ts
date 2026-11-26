import {
  HttpClient,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { inject } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from './api-problem.error';
import { errorReportInterceptor } from './error-report.interceptor';
import { HttpErrorReporter } from './http-error-reporter';
import { problemInterceptor } from './problem.interceptor';

const URL = '/api/internal/account/login';

function problem(errors?: Record<string, string[]>) {
  return {
    status: 400,
    title: 'Invalid request.',
    detail: 'Wrong email or password.',
    code: 'accounts.invalid_credentials',
    errors,
  };
}

describe('errorReportInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;
  let reporter: { report: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    reporter = { report: vi.fn() };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(
          withInterceptors([errorReportInterceptor, problemInterceptor]),
        ),
        provideHttpClientTesting(),
        { provide: HttpErrorReporter, useValue: reporter },
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reports a failed backend request and still rejects it', async () => {
    const response = firstValueFrom(httpClient.post(URL, {}));
    http
      .expectOne(URL)
      .flush(problem(), { status: 400, statusText: 'Bad Request' });

    await expect(response).rejects.toBeInstanceOf(ApiProblemError);
    expect(reporter.report).toHaveBeenCalledWith(
      expect.objectContaining({ message: 'Wrong email or password.' }),
    );
  });

  it('leaves validation problems with field errors to the forms', async () => {
    const response = firstValueFrom(httpClient.post(URL, {}));
    http
      .expectOne(URL)
      .flush(problem({ email: ['Enter a valid email address.'] }), {
        status: 400,
        statusText: 'Bad Request',
      });

    await expect(response).rejects.toBeInstanceOf(ApiProblemError);
    expect(reporter.report).not.toHaveBeenCalled();
  });

  it('does not report requests that are not sent to the backend', async () => {
    const response = firstValueFrom(httpClient.get('i18n/en.json'));
    http
      .expectOne('i18n/en.json')
      .flush('Not found', { status: 404, statusText: 'Not Found' });

    await expect(response).rejects.toBeTruthy();
    expect(reporter.report).not.toHaveBeenCalled();
  });

  it('builds a reporter that itself sends requests without a dependency cycle', async () => {
    TestBed.resetTestingModule();
    const report = vi.fn();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(
          withInterceptors([errorReportInterceptor, problemInterceptor]),
        ),
        provideHttpClientTesting(),
        {
          provide: HttpErrorReporter,
          useFactory: () => {
            void firstValueFrom(inject(HttpClient).get('/api/internal/info'));
            return { report };
          },
        },
      ],
    });
    http = TestBed.inject(HttpTestingController);

    const response = firstValueFrom(TestBed.inject(HttpClient).post(URL, {}));
    http
      .expectOne(URL)
      .flush(problem(), { status: 400, statusText: 'Bad Request' });

    await expect(response).rejects.toBeInstanceOf(ApiProblemError);
    expect(report).toHaveBeenCalledOnce();
    http.expectOne('/api/internal/info').flush({});
  });
});
