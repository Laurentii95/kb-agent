import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { TenantsApiService } from './tenants-api.service';

const CREATED = {
  id: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
  name: 'Bianchi Studio',
  role: 'Owner',
};

describe('TenantsApiService', () => {
  let tenantsApiService: TenantsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    tenantsApiService = TestBed.inject(TenantsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('creates a workspace with its name', async () => {
    const created = tenantsApiService.createTenant({ name: 'Bianchi Studio' });
    const call = http.expectOne({
      method: 'POST',
      url: '/api/internal/tenants',
    });
    call.flush(CREATED);

    expect(await created).toEqual(CREATED);
    expect(call.request.body).toEqual({ name: 'Bianchi Studio' });
  });

  it('rejects a created workspace that does not match the contract', async () => {
    const created = tenantsApiService.createTenant({ name: 'Bianchi Studio' });
    http
      .expectOne('/api/internal/tenants')
      .flush({ ...CREATED, role: 'Superuser' });

    await expect(created).rejects.toBeInstanceOf(z.ZodError);
  });
});
