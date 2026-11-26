import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Injectable } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { BackendHttpService } from './backend-http.service';

const PROBE_RESPONSE = z.object({ id: z.number() });

@Injectable({ providedIn: 'root' })
class ProbesApiService extends BackendHttpService {
  constructor() {
    super('/probes');
  }

  public getProbe(): Promise<z.infer<typeof PROBE_RESPONSE>> {
    return this.get('/42', PROBE_RESPONSE);
  }

  public findProbe(): Promise<z.infer<typeof PROBE_RESPONSE> | null> {
    return this.getOrNull('/current', PROBE_RESPONSE);
  }

  public startProbe(id: number): Promise<void> {
    return this.post('/start', { id });
  }
}

describe('BackendHttpService', () => {
  let probesApiService: ProbesApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    probesApiService = TestBed.inject(ProbesApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads from the route group of the internal API', async () => {
    const probe = probesApiService.getProbe();
    http
      .expectOne({ method: 'GET', url: '/api/internal/probes/42' })
      .flush({ id: 42 });

    expect(await probe).toEqual({ id: 42 });
  });

  it('returns null when an optional resource answers with no content', async () => {
    const probe = probesApiService.findProbe();
    http
      .expectOne({ method: 'GET', url: '/api/internal/probes/current' })
      .flush(null, { status: 204, statusText: 'No Content' });

    expect(await probe).toBeNull();
  });

  it('returns an optional resource validated against its schema', async () => {
    const probe = probesApiService.findProbe();
    http.expectOne('/api/internal/probes/current').flush({ id: 7 });

    expect(await probe).toEqual({ id: 7 });
  });

  it('sends a command as JSON to the route group', async () => {
    const started = probesApiService.startProbe(7);
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/probes/start',
    });
    request.flush(null, { status: 204, statusText: 'No Content' });

    await started;
    expect(request.request.body).toEqual({ id: 7 });
  });

  it('rejects a response that does not match its schema', async () => {
    const probe = probesApiService.getProbe();
    http.expectOne('/api/internal/probes/42').flush({ id: 'forty-two' });

    await expect(probe).rejects.toBeInstanceOf(z.ZodError);
  });
});
