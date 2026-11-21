import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { Injectable } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { z, ZodError } from 'zod';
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

    await expect(probe).rejects.toBeInstanceOf(ZodError);
  });
});
