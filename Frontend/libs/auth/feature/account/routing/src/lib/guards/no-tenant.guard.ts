import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ACCOUNT_PATHS } from '../account-paths';

/**
 * Lets in only signed-in users who belong to no workspace, reading the session when it is not known yet; anonymous
 * callers are sent to the login page, users with a workspace to the home page.
 *
 * @returns `true` for a signed-in user without a workspace, otherwise the login page or the home page.
 */
export const noTenantGuard: CanActivateFn = async () => {
  const sessionFacade = inject(SessionFacade);
  const router = inject(Router);
  if (sessionFacade.session() === null) {
    await sessionFacade.load();
  }
  const session = sessionFacade.session();
  if (session === null) {
    return router.parseUrl(ACCOUNT_PATHS.login);
  }
  return session.tenant === null || router.parseUrl(ACCOUNT_PATHS.home);
};
