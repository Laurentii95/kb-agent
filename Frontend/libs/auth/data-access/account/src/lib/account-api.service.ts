import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import { ConfirmEmailRequest } from './schemas/confirm-email.schema';
import {
  GET_SESSION_RESPONSE,
  GetSessionResponse,
} from './schemas/get-session.schema';
import {
  LOGIN_RESPONSE,
  LoginRequest,
  LoginResponse,
} from './schemas/login.schema';
import { LoginWithAuthenticatorCodeRequest } from './schemas/login-with-authenticator-code.schema';
import { LoginWithRecoveryCodeRequest } from './schemas/login-with-recovery-code.schema';
import { RequestPasswordResetRequest } from './schemas/request-password-reset.schema';
import { ResendEmailConfirmationRequest } from './schemas/resend-email-confirmation.schema';
import { ResetPasswordRequest } from './schemas/reset-password.schema';
import {
  SEARCH_USER_TENANTS_RESPONSE,
  SearchUserTenantsRequest,
  SearchUserTenantsResponse,
  UserTenantSort,
} from './schemas/search-user-tenants.schema';
import { SignUpRequest } from './schemas/sign-up.schema';

const ACCOUNT_ROUTE_GROUP = '/account';

/**
 * The page and the sort order of a search of the tenants of the user, sent in the query string.
 */
export interface UserTenantsPage {
  offset: number;
  limit: number;
  sort: UserTenantSort;
}

/**
 * Calls the endpoints of the backend account route group.
 */
@Injectable({ providedIn: 'root' })
export class AccountApiService extends BackendHttpService {
  constructor() {
    super(ACCOUNT_ROUTE_GROUP);
  }

  /**
   * Creates an account with its own workspace; the backend emails the confirmation link.
   *
   * @param request The new account.
   * @returns Resolves when the backend accepted the sign-up, also when the address already has an account.
   */
  public signUp(request: SignUpRequest): Promise<void> {
    return this.post('/sign-up', request, NO_CONTENT);
  }

  /**
   * Confirms the email address of an account with the values of the confirmation link.
   *
   * @param request The values of the confirmation link.
   * @returns Resolves when the address is confirmed.
   */
  public confirmEmail(request: ConfirmEmailRequest): Promise<void> {
    return this.post('/confirm-email', request, NO_CONTENT);
  }

  /**
   * Asks the backend to email the confirmation link again.
   *
   * @param request The account to confirm.
   * @returns Resolves when the backend accepted the request, whether or not the address has an account.
   */
  public resendEmailConfirmation(
    request: ResendEmailConfirmationRequest,
  ): Promise<void> {
    return this.post('/resend-email-confirmation', request, NO_CONTENT);
  }

  /**
   * Signs in with the authentication cookie, or starts the two-factor step; once signed in, the session must be read
   * to renew the antiforgery token.
   *
   * @param request The credentials.
   * @returns Whether an authenticator or recovery code must still be sent.
   */
  public login(request: LoginRequest): Promise<LoginResponse> {
    return this.post('/login', request, LOGIN_RESPONSE);
  }

  /**
   * Completes the two-factor step with a code of the authenticator app; the session must then be read to renew the
   * antiforgery token.
   *
   * @param request The code of the authenticator app.
   * @returns Resolves when the user is signed in.
   */
  public loginWithAuthenticatorCode(
    request: LoginWithAuthenticatorCodeRequest,
  ): Promise<void> {
    return this.post('/login/authenticator-code', request, NO_CONTENT);
  }

  /**
   * Completes the two-factor step with a recovery code, which is used up; the session must then be read to renew the
   * antiforgery token.
   *
   * @param request The recovery code.
   * @returns Resolves when the user is signed in.
   */
  public loginWithRecoveryCode(
    request: LoginWithRecoveryCodeRequest,
  ): Promise<void> {
    return this.post('/login/recovery-code', request, NO_CONTENT);
  }

  /**
   * Ends the session; the session must then be read to renew the antiforgery token.
   *
   * @returns Resolves when the session has ended.
   */
  public logout(): Promise<void> {
    return this.post('/logout', {}, NO_CONTENT);
  }

  /**
   * Reads the session of the caller, which also renews the antiforgery token.
   *
   * @returns The session, or `null` when nobody is signed in.
   */
  public getSession(): Promise<GetSessionResponse | null> {
    return this.get('/session', GET_SESSION_RESPONSE.nullable());
  }

  /**
   * Searches the tenants the signed-in user is a member of.
   *
   * @param request The filters of the search.
   * @param page The page and the sort order.
   * @returns One page of the tenants found, with their total number.
   */
  public searchUserTenants(
    request: SearchUserTenantsRequest,
    page: UserTenantsPage,
  ): Promise<SearchUserTenantsResponse> {
    return this.post('/tenants/search', request, SEARCH_USER_TENANTS_RESPONSE, {
      ...page,
    });
  }

  /**
   * Makes another tenant of the user the active tenant of the session; the session must then be read to renew the
   * antiforgery token.
   *
   * @param tenantId The tenant to work in.
   * @returns Resolves when the session works in the tenant.
   */
  public switchTenant(tenantId: string): Promise<void> {
    return this.post(`/tenants/${tenantId}/switch`, {}, NO_CONTENT);
  }

  /**
   * Asks the backend to email a password reset link.
   *
   * @param request The account whose password is forgotten.
   * @returns Resolves when the backend accepted the request, whether or not the address has an account.
   */
  public requestPasswordReset(
    request: RequestPasswordResetRequest,
  ): Promise<void> {
    return this.post('/request-password-reset', request, NO_CONTENT);
  }

  /**
   * Sets a new password with the values of the reset link.
   *
   * @param request The values of the reset link and the new password.
   * @returns Resolves when the password has changed.
   */
  public resetPassword(request: ResetPasswordRequest): Promise<void> {
    return this.post('/reset-password', request, NO_CONTENT);
  }
}
