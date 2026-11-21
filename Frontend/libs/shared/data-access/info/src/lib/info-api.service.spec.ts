import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ZodError } from 'zod';
import { InfoApiService } from './info-api.service';

describe('InfoApiService', () => {
  let infoApiService: InfoApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    infoApiService = TestBed.inject(InfoApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('returns the version read from the info endpoint', async () => {
    const info = infoApiService.getInfo();
    http
      .expectOne({ method: 'GET', url: '/api/internal/info' })
      .flush({ version: '1.4.0+3f9a2c1' });

    expect(await info).toEqual({ version: '1.4.0+3f9a2c1' });
  });

  it('rejects a response that does not match the contract', async () => {
    const info = infoApiService.getInfo();
    http.expectOne('/api/internal/info').flush({ release: '1.4.0' });

    await expect(info).rejects.toBeInstanceOf(ZodError);
  });
});
