import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Injectable } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { BackendHttpService, NO_CONTENT } from './backend-http.service';

const PROBE_RESPONSE = z.object({ id: z.number() });
const NO_CONTENT_STATUS = { status: 204, statusText: 'No Content' };

type Probe = z.infer<typeof PROBE_RESPONSE>;

@Injectable({ providedIn: 'root' })
class ProbesApiService extends BackendHttpService {
  constructor() {
    super('/probes');
  }

  public getProbe(): Promise<Probe> {
    return this.get('/42', PROBE_RESPONSE);
  }

  public findProbe(): Promise<Probe | null> {
    return this.get('/current', PROBE_RESPONSE.nullable());
  }

  public startProbe(id: number): Promise<void> {
    return this.post('/start', { id }, NO_CONTENT);
  }

  public copyProbe(id: number): Promise<Probe> {
    return this.post('/copy', { id }, PROBE_RESPONSE);
  }

  public replaceProbe(probe: Probe): Promise<void> {
    return this.put('/42', probe, NO_CONTENT);
  }

  public searchProbes(text: string): Promise<Probe> {
    return this.post('/search', { text }, PROBE_RESPONSE, {
      offset: 20,
      sort: 'IdDesc',
    });
  }

  public deleteProbe(): Promise<void> {
    return this.delete('/42', NO_CONTENT);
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

  it('rejects a response that does not match its schema', async () => {
    const probe = probesApiService.getProbe();
    http.expectOne('/api/internal/probes/42').flush({ id: 'forty-two' });

    await expect(probe).rejects.toBeInstanceOf(z.ZodError);
  });

  it('rejects an answer with no content when the schema requires content', async () => {
    const probe = probesApiService.getProbe();
    http.expectOne('/api/internal/probes/42').flush(null, NO_CONTENT_STATUS);

    await expect(probe).rejects.toBeInstanceOf(z.ZodError);
  });

  it('returns null when a nullable schema meets an answer with no content', async () => {
    const probe = probesApiService.findProbe();
    http
      .expectOne('/api/internal/probes/current')
      .flush(null, NO_CONTENT_STATUS);

    expect(await probe).toBeNull();
  });

  it('returns the content of a nullable schema validated against it', async () => {
    const probe = probesApiService.findProbe();
    http.expectOne('/api/internal/probes/current').flush({ id: 7 });

    expect(await probe).toEqual({ id: 7 });
  });

  it('sends a command as JSON and resolves with nothing when it answers with no content', async () => {
    const started = probesApiService.startProbe(7);
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/probes/start',
    });
    request.flush(null, NO_CONTENT_STATUS);

    await expect(started).resolves.toBeUndefined();
    expect(request.request.body).toEqual({ id: 7 });
  });

  it('rejects content from a command expected to answer with no content', async () => {
    const started = probesApiService.startProbe(7);
    http.expectOne('/api/internal/probes/start').flush({ id: 7 });

    await expect(started).rejects.toBeInstanceOf(z.ZodError);
  });

  it('returns the response of a command validated against its schema', async () => {
    const copy = probesApiService.copyProbe(7);
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/probes/copy',
    });
    request.flush({ id: 8 });

    expect(await copy).toEqual({ id: 8 });
    expect(request.request.body).toEqual({ id: 7 });
  });

  it('replaces a resource with the complete record sent as JSON', async () => {
    const replaced = probesApiService.replaceProbe({ id: 42 });
    const request = http.expectOne({
      method: 'PUT',
      url: '/api/internal/probes/42',
    });
    request.flush(null, NO_CONTENT_STATUS);

    await expect(replaced).resolves.toBeUndefined();
    expect(request.request.body).toEqual({ id: 42 });
  });

  it('sends the query string parameters of a command', async () => {
    const found = probesApiService.searchProbes('x');
    const request = http.expectOne(
      (candidate) => candidate.url === '/api/internal/probes/search',
    );
    request.flush({ id: 1 });

    expect(request.request.params.toString()).toBe('offset=20&sort=IdDesc');
    expect(request.request.body).toEqual({ text: 'x' });
    expect(await found).toEqual({ id: 1 });
  });

  it('deletes a resource and resolves with nothing when it answers with no content', async () => {
    const deleted = probesApiService.deleteProbe();
    http
      .expectOne({ method: 'DELETE', url: '/api/internal/probes/42' })
      .flush(null, NO_CONTENT_STATUS);

    await expect(deleted).resolves.toBeUndefined();
  });
});
