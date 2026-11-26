import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ACCOUNT_PATHS } from '../account-paths';

/**
 * Lets in only callers who are not signed in, sending signed-in users to the home page; reading the session also gives
 * the page the antiforgery token its first request needs.
 *
 * @returns `true` for an anonymous caller, otherwise the home page.
 */
export const guestGuard: CanActivateFn = async () => {
  const sessionFacade = inject(SessionFacade);
  const router = inject(Router);
  if (sessionFacade.session() === null) {
    await sessionFacade.load();
  }
  return (
    sessionFacade.session() === null || router.parseUrl(ACCOUNT_PATHS.home)
  );
};
