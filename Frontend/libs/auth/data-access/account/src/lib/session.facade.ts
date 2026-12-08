import { Injectable, Signal, signal } from '@angular/core';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { AccountApiService } from './account-api.service';
import { TenantsApiService } from './tenants-api.service';
import { toUiLanguage } from './languages';
import { toUiTheme } from './themes';
import { GetSessionResponse } from './schemas/get-session.schema';
import { CreateTenantRequest } from './schemas/create-tenant.schema';
import { LoginRequest } from './schemas/login.schema';
import { LoginWithAuthenticatorCodeRequest } from './schemas/login-with-authenticator-code.schema';
import { LoginWithRecoveryCodeRequest } from './schemas/login-with-recovery-code.schema';

const SESSION_INVALID = 'accounts.session_invalid';

/**
 * The session of a signed-in user: who they are and the workspace they work in, if they belong to one.
 */
export type Session = GetSessionResponse;

/**
 * The session of the user, shared by both apps: sign-in, sign-out and the current workspace.
 */
@Injectable({ providedIn: 'root' })
export class SessionFacade {
  /**
   * The session, or `null` when nobody is signed in or before it is loaded.
   */
  public readonly session: Signal<Session | null>;

  private readonly _session = signal<Session | null>(null);

  constructor(
    private readonly _accountApiService: AccountApiService,
    private readonly _tenantsApiService: TenantsApiService,
    private readonly _preferencesFacade: PreferencesFacade,
  ) {
    this.session = this._session.asReadonly();
  }

  /**
   * Reads the session from the backend; a session that is no longer valid is ended.
   *
   * @returns Resolves when the session is known.
   */
  public async load(): Promise<void> {
    await this._reload();
  }

  /**
   * Signs in and reads the new session, switching the UI to the theme and the language of the user; with two-factor authentication,
   * it only starts the two-factor step.
   *
   * @param request The credentials.
   * @returns Whether an authenticator or recovery code must still be sent; rejects with an `ApiProblemError` when the
   * credentials are refused.
   */
  public async login(request: LoginRequest): Promise<boolean> {
    const { twoFactorRequired } = await this._accountApiService.login(request);
    if (!twoFactorRequired) {
      await this._reload();
    }
    return twoFactorRequired;
  }

  /**
   * Completes the two-factor step with a code of the authenticator app and reads the new session.
   *
   * @param request The code of the authenticator app.
   * @returns Resolves when the user is signed in; rejects with an `ApiProblemError` when the code is refused or the
   * step expired.
   */
  public async loginWithAuthenticatorCode(
    request: LoginWithAuthenticatorCodeRequest,
  ): Promise<void> {
    await this._accountApiService.loginWithAuthenticatorCode(request);
    await this._reload();
  }

  /**
   * Completes the two-factor step with a recovery code, which is used up, and reads the new session.
   *
   * @param request The recovery code.
   * @returns Resolves when the user is signed in; rejects with an `ApiProblemError` when the code is refused or the
   * step expired.
   */
  public async loginWithRecoveryCode(
    request: LoginWithRecoveryCodeRequest,
  ): Promise<void> {
    await this._accountApiService.loginWithRecoveryCode(request);
    await this._reload();
  }

  /**
   * Makes another workspace of the user the current one and reads the new session.
   *
   * @param tenantId The workspace to work in.
   * @returns Resolves when the session works in the workspace; rejects with an `ApiProblemError` when the user is not
   * a member of it.
   */
  public async switchTenant(tenantId: string): Promise<void> {
    await this._accountApiService.switchTenant(tenantId);
    await this._reload();
  }

  /**
   * Creates a workspace owned by the user, makes it the current one and reads the new session.
   *
   * @param request The name of the workspace.
   * @returns Resolves when the session works in the new workspace; rejects with an `ApiProblemError` when the name is
   * refused or the user already owns as many workspaces as allowed.
   */
  public async createTenant(request: CreateTenantRequest): Promise<void> {
    await this._tenantsApiService.createTenant(request);
    await this._reload();
  }

  /**
   * Signs out and forgets the session.
   *
   * @returns Resolves when the session has ended.
   */
  public async logout(): Promise<void> {
    await this._accountApiService.logout();
    await this._reload();
  }

  private async _reload(): Promise<void> {
    const session = await this._accountApiService
      .getSession()
      .catch((error: Error) => this._endInvalidSession(error));
    this._session.set(session);
    if (session === null) {
      this._preferencesFacade.forgetProfile();
      return;
    }
    await this._preferencesFacade.applyProfile(
      toUiTheme(session.theme),
      toUiLanguage(session.language),
    );
  }

  private async _endInvalidSession(error: Error): Promise<null> {
    if (!(error instanceof ApiProblemError) || error.code !== SESSION_INVALID) {
      throw error;
    }
    await this._accountApiService.logout();
    return this._accountApiService.getSession().then(() => null);
  }
}
