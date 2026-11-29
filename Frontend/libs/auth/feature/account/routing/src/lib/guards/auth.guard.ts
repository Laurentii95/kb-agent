import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ACCOUNT_PATHS } from '../account-paths';
import { RETURN_URL_PARAM } from '../return-url';

/**
 * Lets only signed-in users in, reading the session when it is not known yet; anyone else is sent to the login page,
 * which returns to the requested page after signing in.
 *
 * @param _route The route being activated.
 * @param state The navigation, whose URL is the page to return to.
 * @returns `true` for a signed-in user, otherwise the login page.
 */
export const authGuard: CanActivateFn = async (_route, state) => {
  const sessionFacade = inject(SessionFacade);
  const router = inject(Router);
  if (sessionFacade.session() === null) {
    await sessionFacade.load();
  }
  return (
    sessionFacade.session() !== null ||
    router.createUrlTree([ACCOUNT_PATHS.login], {
      queryParams: returnUrlParams(state.url),
    })
  );
};

function returnUrlParams(url: string | undefined): Record<string, string> {
  return url === undefined || url === ACCOUNT_PATHS.home
    ? {}
    : { [RETURN_URL_PARAM]: url };
}
