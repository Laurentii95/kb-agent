import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { DOCUMENT } from '@angular/core';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { AccountApiService } from './account-api.service';
import { CreateTenantResponse } from './schemas/create-tenant.schema';
import { GetSessionResponse } from './schemas/get-session.schema';
import { SessionFacade } from './session.facade';
import { TenantsApiService } from './tenants-api.service';

const SESSION: GetSessionResponse = {
  userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  email: 'mario@example.com',
  language: 'De',
  theme: 'System',
  tenant: {
    id: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
    name: 'Rossi Consulting',
    role: 'Owner',
  },
};

type AccountApi = Pick<
  AccountApiService,
  | 'login'
  | 'loginWithAuthenticatorCode'
  | 'loginWithRecoveryCode'
  | 'logout'
  | 'getSession'
  | 'switchTenant'
>;

type TenantsApi = Pick<TenantsApiService, 'createTenant'>;

function createFacade(
  accountApiService: AccountApi,
  tenantsApiService: TenantsApi = fakeTenantsApi(),
): SessionFacade {
  TestBed.configureTestingModule({
    providers: [
      provideTranslateService(),
      { provide: AccountApiService, useValue: accountApiService },
      { provide: TenantsApiService, useValue: tenantsApiService },
    ],
  });
  return TestBed.inject(SessionFacade);
}

function fakeApi(sessions: (GetSessionResponse | null | Error)[]): AccountApi {
  return {
    login: vi.fn(() => Promise.resolve({ twoFactorRequired: false })),
    loginWithAuthenticatorCode: vi.fn(() => Promise.resolve()),
    loginWithRecoveryCode: vi.fn(() => Promise.resolve()),
    logout: vi.fn(() => Promise.resolve()),
    switchTenant: vi.fn(() => Promise.resolve()),
    getSession: vi.fn(() => {
      const next = sessions.shift() ?? null;
      return next instanceof Error
        ? Promise.reject(next)
        : Promise.resolve(next);
    }),
  };
}

const CREATED_TENANT: CreateTenantResponse = {
  id: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c40',
  name: 'Bianchi Studio',
  role: 'Owner',
};

function fakeTenantsApi(): TenantsApi {
  return {
    createTenant: vi.fn(() => Promise.resolve(CREATED_TENANT)),
  };
}

describe('SessionFacade', () => {
  afterEach(() => {
    localStorage.clear();
    TestBed.inject(DOCUMENT).documentElement.style.removeProperty(
      'color-scheme',
    );
  });

  it('has no session before loading', () => {
    const facade = createFacade(fakeApi([SESSION]));

    expect(facade.session()).toBeNull();
  });

  it('loads the session and switches the UI to the language of the user', async () => {
    const facade = createFacade(fakeApi([SESSION]));

    await facade.load();

    expect(facade.session()).toEqual(SESSION);
    expect(TestBed.inject(TranslateService).getCurrentLang()).toBe('de');
  });

  it('reads the new session after signing in', async () => {
    const api = fakeApi([SESSION]);
    const facade = createFacade(api);
    const credentials = { email: SESSION.email, password: 'Correct-horse-42' };

    await facade.login(credentials);

    expect(api.login).toHaveBeenCalledWith(credentials);
    expect(facade.session()).toEqual(SESSION);
  });

  it('switches the UI to the theme of the user', async () => {
    const facade = createFacade(fakeApi([{ ...SESSION, theme: 'Dark' }]));

    await facade.load();

    expect(TestBed.inject(PreferencesFacade).theme()).toBe('dark');
  });

  it('only starts the two-factor step when the second factor is required', async () => {
    const api = fakeApi([SESSION]);
    api.login = vi.fn(() => Promise.resolve({ twoFactorRequired: true }));
    const facade = createFacade(api);

    const twoFactorRequired = await facade.login({
      email: SESSION.email,
      password: 'Correct-horse-42',
    });

    expect(twoFactorRequired).toBe(true);
    expect(api.getSession).not.toHaveBeenCalled();
    expect(facade.session()).toBeNull();
  });

  it('reads the new session after the code of the authenticator app', async () => {
    const api = fakeApi([SESSION]);
    const facade = createFacade(api);

    await facade.loginWithAuthenticatorCode({ code: '123456' });

    expect(api.loginWithAuthenticatorCode).toHaveBeenCalledWith({
      code: '123456',
    });
    expect(facade.session()).toEqual(SESSION);
  });

  it('reads the new session after a recovery code', async () => {
    const api = fakeApi([SESSION]);
    const facade = createFacade(api);

    await facade.loginWithRecoveryCode({ recoveryCode: 'AB12C-DE34F' });

    expect(api.loginWithRecoveryCode).toHaveBeenCalledWith({
      recoveryCode: 'AB12C-DE34F',
    });
    expect(facade.session()).toEqual(SESSION);
  });

  it('reads the new session after switching workspace', async () => {
    const switchedTenantId = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3f';
    const switched: GetSessionResponse = {
      ...SESSION,
      tenant: {
        id: switchedTenantId,
        name: 'Bianchi Studio',
        role: 'Member',
      },
    };
    const api = fakeApi([SESSION, switched]);
    const facade = createFacade(api);
    await facade.load();

    await facade.switchTenant(switchedTenantId);

    expect(api.switchTenant).toHaveBeenCalledWith(switchedTenantId);
    expect(facade.session()).toEqual(switched);
  });

  it('reads the new session after creating a workspace', async () => {
    const created: GetSessionResponse = { ...SESSION, tenant: CREATED_TENANT };
    const tenantsApi = fakeTenantsApi();
    const facade = createFacade(fakeApi([SESSION, created]), tenantsApi);
    await facade.load();

    await facade.createTenant({ name: 'Bianchi Studio' });

    expect(tenantsApi.createTenant).toHaveBeenCalledWith({
      name: 'Bianchi Studio',
    });
    expect(facade.session()).toEqual(created);
  });

  it('forgets the session after signing out', async () => {
    const api = fakeApi([SESSION, null]);
    const facade = createFacade(api);
    await facade.load();

    await facade.logout();

    expect(api.logout).toHaveBeenCalled();
    expect(facade.session()).toBeNull();
  });

  it('ends a session that is no longer valid', async () => {
    const api = fakeApi([
      new ApiProblemError({
        status: 403,
        title: 'The operation is not allowed.',
        detail: 'Your session is no longer valid. Sign in again.',
        code: 'accounts.session_invalid',
      }),
      null,
    ]);
    const facade = createFacade(api);

    await facade.load();

    expect(api.logout).toHaveBeenCalled();
    expect(facade.session()).toBeNull();
  });

  it('reports any other failure of the session read', async () => {
    const facade = createFacade(fakeApi([new Error('offline')]));

    await expect(facade.load()).rejects.toThrow('offline');
  });
});
