import { Injectable, Signal, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { AccountApiService } from './account-api.service';
import { toUiLanguage } from './languages';
import { GetSessionResponse } from './schemas/get-session.schema';
import { LoginRequest } from './schemas/login.schema';

const SESSION_INVALID = 'accounts.session_invalid';

/**
 * The session of a signed-in user: who they are and the workspace they work in.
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
    private readonly _translateService: TranslateService,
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
   * Signs in and reads the new session, switching the UI to the language of the user.
   *
   * @param request The credentials.
   * @returns Resolves when the user is signed in; rejects with an `ApiProblemError` when the credentials are refused.
   */
  public async login(request: LoginRequest): Promise<void> {
    await this._accountApiService.login(request);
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
    if (session !== null) {
      await firstValueFrom(
        this._translateService.use(toUiLanguage(session.language)),
      );
    }
  }

  private async _endInvalidSession(error: Error): Promise<null> {
    if (!(error instanceof ApiProblemError) || error.code !== SESSION_INVALID) {
      throw error;
    }
    await this._accountApiService.logout();
    return this._accountApiService.getSession().then(() => null);
  }
}
