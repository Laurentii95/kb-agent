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
import { firstValueFrom } from 'rxjs';
import { HttpActivityFacade } from './http-activity.facade';
import { httpActivityInterceptor } from './http-activity.interceptor';

const URL = '/api/internal/info';

describe('HttpActivityFacade', () => {
  let httpClient: HttpClient;
  let http: HttpTestingController;
  let activity: HttpActivityFacade;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([httpActivityInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    httpClient = TestBed.inject(HttpClient);
    http = TestBed.inject(HttpTestingController);
    activity = TestBed.inject(HttpActivityFacade);
  });

  afterEach(() => http.verify());

  it('is busy while a request is pending and idle once it completes', async () => {
    expect(activity.busy()).toBe(false);

    const response = firstValueFrom(httpClient.get(URL));
    expect(activity.busy()).toBe(true);

    http.expectOne(URL).flush({});
    await response;
    expect(activity.busy()).toBe(false);
  });

  it('is idle again after a request fails', async () => {
    const response = firstValueFrom(httpClient.get(URL));
    http
      .expectOne(URL)
      .flush('Down', { status: 503, statusText: 'Service Unavailable' });

    await expect(response).rejects.toBeTruthy();
    expect(activity.busy()).toBe(false);
  });

  it('stays busy until every concurrent request is done', async () => {
    const first = firstValueFrom(httpClient.get(URL));
    const second = firstValueFrom(httpClient.get(`${URL}?again`));

    http.expectOne(URL).flush({});
    await first;
    expect(activity.busy()).toBe(true);

    http.expectOne(`${URL}?again`).flush({});
    await second;
    expect(activity.busy()).toBe(false);
  });
});
