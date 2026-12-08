import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { UsageLimitApiService } from './usage-limit-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const USAGE_LIMIT = {
  monthlyLimitUsd: 50,
  month: '2026-12-01',
  spentUsd: 12.3456,
};

describe('UsageLimitApiService', () => {
  let usageLimitApiService: UsageLimitApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    usageLimitApiService = TestBed.inject(UsageLimitApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the usage limit at the root of the route group', async () => {
    const usageLimit = usageLimitApiService.getUsageLimit();
    http
      .expectOne({ method: 'GET', url: '/api/internal/admin/usage-limit' })
      .flush(USAGE_LIMIT);

    await expect(usageLimit).resolves.toEqual(USAGE_LIMIT);
  });

  it('rejects a usage limit that does not match the contract', async () => {
    const usageLimit = usageLimitApiService.getUsageLimit();
    http
      .expectOne('/api/internal/admin/usage-limit')
      .flush({ ...USAGE_LIMIT, month: 'December' });

    await expect(usageLimit).rejects.toBeInstanceOf(z.ZodError);
  });

  it('replaces the usage limit', async () => {
    const saved = usageLimitApiService.updateUsageLimit({
      monthlyLimitUsd: null,
    });
    const request = http.expectOne({
      method: 'PUT',
      url: '/api/internal/admin/usage-limit',
    });
    request.flush(null, NO_CONTENT);

    expect(request.request.body).toEqual({ monthlyLimitUsd: null });
    await expect(saved).resolves.toBeUndefined();
  });
});
