import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { Session, SessionFacade } from '#kb-agent/auth/data-access/account';
import { authGuard } from './auth.guard';
import { guestGuard } from './guest.guard';

const SESSION: Session = {
  userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  tenantId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
  tenantName: 'Rossi Consulting',
  tenantRole: 'Owner',
};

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
      provideRouter([]),
      { provide: SessionFacade, useValue: sessionFacade },
    ],
  });
  return sessionFacade;
}

function run(
  guard: typeof authGuard,
  url?: string,
): Promise<boolean | UrlTree> {
  return TestBed.runInInjectionContext(
    () =>
      guard(
        {} as ActivatedRouteSnapshot,
        { url } as RouterStateSnapshot,
      ) as Promise<boolean | UrlTree>,
  );
}

function urlOf(result: boolean | UrlTree): string {
  return result instanceof UrlTree
    ? TestBed.inject(Router).serializeUrl(result)
    : String(result);
}

describe('authGuard', () => {
  it('lets a signed-in user in after reading the session', async () => {
    const sessionFacade = setUp(SESSION);

    const result = await run(authGuard);

    expect(sessionFacade.load).toHaveBeenCalledOnce();
    expect(result).toBe(true);
  });

  it('sends an anonymous caller to the login page', async () => {
    setUp(null);

    expect(urlOf(await run(authGuard))).toBe('/login');
  });

  it('asks the login page to return to the requested page', async () => {
    setUp(null);

    expect(urlOf(await run(authGuard, '/collections'))).toBe(
      '/login?returnUrl=%2Fcollections',
    );
  });
});

describe('guestGuard', () => {
  it('lets an anonymous caller in after reading the session', async () => {
    const sessionFacade = setUp(null);

    const result = await run(guestGuard);

    expect(sessionFacade.load).toHaveBeenCalledOnce();
    expect(result).toBe(true);
  });

  it('sends a signed-in user to the home page', async () => {
    setUp(SESSION);

    expect(urlOf(await run(guestGuard))).toBe('/');
  });
});
