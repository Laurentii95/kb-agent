import { ParamMap } from '@angular/router';
import * as z from 'zod';
import { ACCOUNT_PATHS } from './account-paths';

/**
 * The query string parameter of the login page holding the page to return to after signing in.
 */
export const RETURN_URL_PARAM = 'returnUrl';

const APP_PATH = /^\/(?![/\\])/;

const RETURN_URL = z.string().regex(APP_PATH);

/**
 * Reads the page to return to after signing in, accepting only a path of the running app, so the parameter can never
 * send the user to another site.
 *
 * @param queryParams The query string parameters of the account page.
 * @returns The path to return to, or the home page when the parameter is missing or not a path of the app.
 */
export function returnUrlFrom(queryParams: ParamMap): string {
  const returnUrl = RETURN_URL.safeParse(queryParams.get(RETURN_URL_PARAM));
  return returnUrl.success ? returnUrl.data : ACCOUNT_PATHS.home;
}
