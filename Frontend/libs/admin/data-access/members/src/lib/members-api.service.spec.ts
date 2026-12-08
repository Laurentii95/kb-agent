import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MembersApiService } from './members-api.service';
import { MemberResponse } from './schemas/member.schema';

const NO_CONTENT = { status: 204, statusText: 'No Content' };
const ID = '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a';
const MEMBERS_PATH = '/api/internal/admin/members';

const MEMBER: MemberResponse = {
  id: ID,
  email: 'anna@example.com',
  role: 'Member',
  joinedAt: '2026-12-08T10:00:00+00:00',
  canChangeRole: true,
  canRemove: true,
  canTransferOwnership: false,
  canChangeLlmAccess: true,
};

describe('MembersApiService', () => {
  let api: MembersApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(MembersApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with the filters in the body and the page in the query string', async () => {
    const page = api.searchMembers(
      { role: ['Member'], search: 'anna' },
      { offset: 20, limit: 10, sort: 'EmailAsc' },
    );
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === `${MEMBERS_PATH}/search`,
    );
    request.flush({ items: [MEMBER], totalCount: 1, offset: 20, limit: 10 });

    expect(request.request.body).toEqual({ role: ['Member'], search: 'anna' });
    expect(request.request.params.get('offset')).toBe('20');
    expect(request.request.params.get('limit')).toBe('10');
    expect(request.request.params.get('sort')).toBe('EmailAsc');
    await expect(page).resolves.toEqual({
      items: [MEMBER],
      totalCount: 1,
      offset: 20,
      limit: 10,
    });
  });

  it('changes the role with a put on the membership', async () => {
    const changed = api.changeMemberRole(ID, { role: 'Admin' });
    const request = http.expectOne(`${MEMBERS_PATH}/${ID}`);
    request.flush(null, NO_CONTENT);

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ role: 'Admin' });
    await expect(changed).resolves.toBeUndefined();
  });

  it('removes a member with a delete on the membership', async () => {
    const removed = api.removeMember(ID);
    const request = http.expectOne(`${MEMBERS_PATH}/${ID}`);
    request.flush(null, NO_CONTENT);

    expect(request.request.method).toBe('DELETE');
    await expect(removed).resolves.toBeUndefined();
  });

  it('transfers the ownership with the password in the body', async () => {
    const transferred = api.transferOwnership(ID, { password: 'secret' });
    const request = http.expectOne(`${MEMBERS_PATH}/${ID}/transfer-ownership`);
    request.flush(null, NO_CONTENT);

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ password: 'secret' });
    await expect(transferred).resolves.toBeUndefined();
  });

  it('rejects a member without the actions the user can take', async () => {
    const page = api.searchMembers(
      { role: null, search: null },
      { offset: 0, limit: 20, sort: 'JoinedAtDesc' },
    );
    http
      .expectOne(`${MEMBERS_PATH}/search?offset=0&limit=20&sort=JoinedAtDesc`)
      .flush({
        items: [{ id: ID, email: 'anna@example.com', role: 'Member' }],
        totalCount: 1,
        offset: 0,
        limit: 20,
      });

    await expect(page).rejects.toBeTruthy();
  });
});
