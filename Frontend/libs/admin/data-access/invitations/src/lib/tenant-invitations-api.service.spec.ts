import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { InvitationResponse } from './schemas/invitation.schema';
import { TenantInvitationsApiService } from './tenant-invitations-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const INVITATION: InvitationResponse = {
  id: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a',
  email: 'anna@example.com',
  role: 'Member',
  status: 'Pending',
  createdAt: '2026-12-08T10:00:00+00:00',
  expiresAt: '2026-12-15T10:00:00+00:00',
};

describe('TenantInvitationsApiService', () => {
  let api: TenantInvitationsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(TenantInvitationsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with the filters in the body and the page in the query string', async () => {
    const page = api.searchInvitations(
      { status: ['Pending'], search: 'anna' },
      { offset: 20, limit: 10, sort: 'EmailAsc' },
    );
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/admin/invitations/search',
    );
    request.flush({
      items: [INVITATION],
      totalCount: 1,
      offset: 20,
      limit: 10,
    });

    expect(request.request.body).toEqual({
      status: ['Pending'],
      search: 'anna',
    });
    expect(request.request.params.get('offset')).toBe('20');
    expect(request.request.params.get('limit')).toBe('10');
    expect(request.request.params.get('sort')).toBe('EmailAsc');
    await expect(page).resolves.toEqual({
      items: [INVITATION],
      totalCount: 1,
      offset: 20,
      limit: 10,
    });
  });

  it('creates an invitation at the root of the route group', async () => {
    const created = api.createInvitation({
      email: 'anna@example.com',
      role: 'Admin',
    });
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/admin/invitations',
    });
    request.flush(INVITATION);

    expect(request.request.body).toEqual({
      email: 'anna@example.com',
      role: 'Admin',
    });
    await expect(created).resolves.toEqual(INVITATION);
  });

  it('rejects an invitation that does not match the contract', async () => {
    const created = api.createInvitation({
      email: 'anna@example.com',
      role: 'Member',
    });
    http
      .expectOne('/api/internal/admin/invitations')
      .flush({ ...INVITATION, status: 'Unknown' });

    await expect(created).rejects.toBeInstanceOf(z.ZodError);
  });

  it('revokes an invitation', async () => {
    const revoked = api.revokeInvitation(INVITATION.id);
    http
      .expectOne({
        method: 'POST',
        url: `/api/internal/admin/invitations/${INVITATION.id}/revoke`,
      })
      .flush(null, NO_CONTENT);

    await expect(revoked).resolves.toBeUndefined();
  });
});
