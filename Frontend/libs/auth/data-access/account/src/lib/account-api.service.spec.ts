import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { AccountApiService } from './account-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const TENANT_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e';

const SESSION = {
  userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  tenant: {
    id: TENANT_ID,
    name: 'Rossi Consulting',
    role: 'Owner',
  },
};

describe('AccountApiService', () => {
  let accountApiService: AccountApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    accountApiService = TestBed.inject(AccountApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('sends the new account to the sign-up endpoint', async () => {
    const request = {
      email: 'mario@example.com',
      password: 'Correct-horse-42',
      workspaceName: 'Rossi Consulting',
      language: 'It',
    } as const;
    const signUp = accountApiService.signUp(request);
    const call = http.expectOne({
      method: 'POST',
      url: '/api/internal/account/sign-up',
    });
    call.flush(null, NO_CONTENT);

    await signUp;
    expect(call.request.body).toEqual(request);
  });

  it('returns whether the login endpoint asks for the second factor', async () => {
    const login = accountApiService.login({
      email: 'mario@example.com',
      password: 'Correct-horse-42',
    });
    http
      .expectOne({ method: 'POST', url: '/api/internal/account/login' })
      .flush({ twoFactorRequired: true });

    await expect(login).resolves.toEqual({ twoFactorRequired: true });
  });

  it('sends the code of the authenticator app to complete the two-factor step', async () => {
    const login = accountApiService.loginWithAuthenticatorCode({
      code: '123456',
    });
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/account/login/authenticator-code',
    });
    request.flush(null, NO_CONTENT);

    await expect(login).resolves.toBeUndefined();
    expect(request.request.body).toEqual({ code: '123456' });
  });

  it('sends a recovery code to complete the two-factor step', async () => {
    const login = accountApiService.loginWithRecoveryCode({
      recoveryCode: 'AB12C-DE34F',
    });
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/account/login/recovery-code',
    });
    request.flush(null, NO_CONTENT);

    await expect(login).resolves.toBeUndefined();
    expect(request.request.body).toEqual({ recoveryCode: 'AB12C-DE34F' });
  });

  it('returns the session read from the session endpoint', async () => {
    const session = accountApiService.getSession();
    http
      .expectOne({ method: 'GET', url: '/api/internal/account/session' })
      .flush(SESSION);

    expect(await session).toEqual(SESSION);
  });

  it('returns no session when nobody is signed in', async () => {
    const session = accountApiService.getSession();
    http.expectOne('/api/internal/account/session').flush(null, NO_CONTENT);

    expect(await session).toBeNull();
  });

  it('rejects a session that does not match the contract', async () => {
    const session = accountApiService.getSession();
    http.expectOne('/api/internal/account/session').flush({
      ...SESSION,
      tenant: { id: TENANT_ID, name: 'Rossi Consulting', role: 'Superuser' },
    });

    await expect(session).rejects.toBeInstanceOf(z.ZodError);
  });

  it.each([
    [
      'confirm-email',
      () =>
        accountApiService.confirmEmail({
          userId: SESSION.userId,
          token: 'token',
        }),
    ],
    [
      'resend-email-confirmation',
      () =>
        accountApiService.resendEmailConfirmation({
          email: 'mario@example.com',
          app: 'Web',
        }),
    ],
    ['logout', () => accountApiService.logout()],
    [
      'request-password-reset',
      () =>
        accountApiService.requestPasswordReset({
          email: 'mario@example.com',
          app: 'Admin',
        }),
    ],
    [
      'reset-password',
      () =>
        accountApiService.resetPassword({
          userId: SESSION.userId,
          token: 'token',
          newPassword: 'Brand-new-password-9',
        }),
    ],
  ])('posts to the %s endpoint', async (operation, call) => {
    const result = call();
    http
      .expectOne({ method: 'POST', url: `/api/internal/account/${operation}` })
      .flush(null, NO_CONTENT);

    await expect(result).resolves.toBeUndefined();
  });

  it('searches the tenants of the user with the page in the query string', async () => {
    const tenant = {
      tenantId: TENANT_ID,
      name: 'Rossi Consulting',
      role: 'Admin',
    };
    const page = accountApiService.searchUserTenants(
      { search: null },
      { offset: 0, limit: 200, sort: 'NameAsc' },
    );
    const call = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/account/tenants/search',
    );
    call.flush({ items: [tenant], totalCount: 1, offset: 0, limit: 200 });

    expect(call.request.body).toEqual({ search: null });
    expect(call.request.params.get('limit')).toBe('200');
    expect(call.request.params.get('sort')).toBe('NameAsc');
    await expect(page).resolves.toEqual({
      items: [tenant],
      totalCount: 1,
      offset: 0,
      limit: 200,
    });
  });

  it('switches the session to a tenant', async () => {
    const switched = accountApiService.switchTenant(TENANT_ID);
    http
      .expectOne({
        method: 'POST',
        url: `/api/internal/account/tenants/${TENANT_ID}/switch`,
      })
      .flush(null, NO_CONTENT);

    await expect(switched).resolves.toBeUndefined();
  });
});
