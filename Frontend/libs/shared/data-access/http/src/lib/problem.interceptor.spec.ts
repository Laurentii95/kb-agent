import {
  HttpClient,
  HttpErrorResponse,
  provideHttpClient,
  withInterceptors,
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from './api-problem.error';
import { problemInterceptor } from './problem.interceptor';

const URL = '/api/internal/account/sign-up';

describe('problemInterceptor', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([problemInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('turns a backend problem into a problem error with its code and fields', async () => {
    const response = firstValueFrom(httpClient.post(URL, {}));
    http.expectOne(URL).flush(
      {
        status: 400,
        title: 'La richiesta non è valida.',
        detail: 'Uno o più campi non sono validi.',
        code: 'common.validation_failed',
        traceId: '4bf92f3577b34da6a3ce929d0e0e4736',
        errors: { email: ['Inserisci un indirizzo email valido.'] },
      },
      { status: 400, statusText: 'Bad Request' },
    );

    const error = await response.catch((rejection: Error) => rejection);

    expect(error).toBeInstanceOf(ApiProblemError);
    expect(error).toMatchObject({
      status: 400,
      code: 'common.validation_failed',
      message: 'Uno o più campi non sono validi.',
      traceId: '4bf92f3577b34da6a3ce929d0e0e4736',
      fieldErrors: { email: ['Inserisci un indirizzo email valido.'] },
    });
  });

  it('keeps an error whose body is not a backend problem', async () => {
    const response = firstValueFrom(httpClient.post(URL, {}));
    http
      .expectOne(URL)
      .flush('Bad gateway', { status: 502, statusText: 'Bad Gateway' });

    await expect(response).rejects.toBeInstanceOf(HttpErrorResponse);
  });
});
