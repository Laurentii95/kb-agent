import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, Routes } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Session, SessionFacade } from '#kb-agent/auth/data-access/account';
import { authGuard } from './auth.guard';
import { guestGuard } from './guest.guard';
import { noTenantGuard } from './no-tenant.guard';

const SESSION: Session = {
  userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  tenant: {
    id: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
    name: 'Rossi Consulting',
    role: 'Owner',
  },
};

const SESSION_WITHOUT_TENANT: Session = { ...SESSION, tenant: null };

const ROUTES: Routes = [
  { path: 'no-workspace', canActivate: [noTenantGuard], children: [] },
  { path: '', canActivate: [authGuard], children: [] },
  { path: 'collections', canActivate: [authGuard], children: [] },
  { path: 'login', canActivate: [guestGuard], children: [] },
];

function setUp(loadedSession: Session | null): { load: () => Promise<void> } {
  const session = signal<Session | null>(null);
  const sessionFacade = {
    session: session.asReadonly(),
    load: vi.fn(() => {
      session.set(loadedSession);
      return Promise.resolve();
    }),
  };
  TestBed.configureTestingModule({
    providers: [
      provideRouter(ROUTES),
      { provide: SessionFacade, useValue: sessionFacade },
    ],
  });
  return sessionFacade;
}

async function navigate(url: string): Promise<string> {
  const harness = await RouterTestingHarness.create();
  await harness.navigateByUrl(url);
  return TestBed.inject(Router).url;
}

describe('authGuard', () => {
  it('lets a signed-in user in after reading the session', async () => {
    const sessionFacade = setUp(SESSION);

    const url = await navigate('/collections');

    expect(sessionFacade.load).toHaveBeenCalledOnce();
    expect(url).toBe('/collections');
  });

  it('sends an anonymous caller to the login page', async () => {
    setUp(null);

    expect(await navigate('/')).toBe('/login');
  });

  it('sends a user who belongs to no workspace to the page without workspace', async () => {
    setUp(SESSION_WITHOUT_TENANT);

    expect(await navigate('/collections')).toBe('/no-workspace');
  });

  it('asks the login page to return to the requested page', async () => {
    setUp(null);

    expect(await navigate('/collections')).toBe(
      '/login?returnUrl=%2Fcollections',
    );
  });
});

describe('guestGuard', () => {
  it('lets an anonymous caller in after reading the session', async () => {
    const sessionFacade = setUp(null);

    const url = await navigate('/login');

    expect(sessionFacade.load).toHaveBeenCalledOnce();
    expect(url).toBe('/login');
  });

  it('sends a signed-in user to the home page', async () => {
    setUp(SESSION);

    expect(await navigate('/login')).toBe('/');
  });
});

describe('noTenantGuard', () => {
  it('lets in a signed-in user who belongs to no workspace', async () => {
    const sessionFacade = setUp(SESSION_WITHOUT_TENANT);

    const url = await navigate('/no-workspace');

    expect(sessionFacade.load).toHaveBeenCalledOnce();
    expect(url).toBe('/no-workspace');
  });

  it('sends a user with a workspace to the home page', async () => {
    setUp(SESSION);

    expect(await navigate('/no-workspace')).toBe('/');
  });

  it('sends an anonymous caller to the login page', async () => {
    setUp(null);

    expect(await navigate('/no-workspace')).toBe('/login');
  });
});
