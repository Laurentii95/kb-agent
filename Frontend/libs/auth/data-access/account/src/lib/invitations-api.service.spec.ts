import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { InvitationsApiService } from './invitations-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };
const TENANT_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d';
const INVITATION_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e';

const PREVIEW = {
  tenantName: 'Rossi Consulting',
  email: 'ada@example.com',
  role: 'Member',
  expiresAt: '2026-12-15T10:00:00+00:00',
  accountExists: false,
};

describe('InvitationsApiService', () => {
  let invitationsApiService: InvitationsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    invitationsApiService = TestBed.inject(InvitationsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the invitation of a link', async () => {
    const request = { tenantId: TENANT_ID, token: 'secret' };
    const inspect = invitationsApiService.inspectInvitation(
      INVITATION_ID,
      request,
    );
    const call = http.expectOne({
      method: 'POST',
      url: `/api/internal/invitations/${INVITATION_ID}/inspect`,
    });
    call.flush(PREVIEW);

    expect(await inspect).toEqual(PREVIEW);
    expect(call.request.body).toEqual(request);
  });

  it('accepts the invitation of a link', async () => {
    const request = {
      tenantId: TENANT_ID,
      token: 'secret',
      password: null,
      language: 'It',
    } as const;
    const accept = invitationsApiService.acceptInvitation(
      INVITATION_ID,
      request,
    );
    const call = http.expectOne({
      method: 'POST',
      url: `/api/internal/invitations/${INVITATION_ID}/accept`,
    });
    call.flush(null, NO_CONTENT);

    await accept;
    expect(call.request.body).toEqual(request);
  });
});
