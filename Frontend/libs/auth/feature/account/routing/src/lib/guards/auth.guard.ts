import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ACCOUNT_PATHS } from '../account-paths';

/**
 * Lets only signed-in users in, reading the session when it is not known yet; anyone else is sent to the login page.
 *
 * @returns `true` for a signed-in user, otherwise the login page.
 */
export const authGuard: CanActivateFn = async () => {
  const sessionFacade = inject(SessionFacade);
  const router = inject(Router);
  if (sessionFacade.session() === null) {
    await sessionFacade.load();
  }
  return (
    sessionFacade.session() !== null || router.parseUrl(ACCOUNT_PATHS.login)
  );
};
