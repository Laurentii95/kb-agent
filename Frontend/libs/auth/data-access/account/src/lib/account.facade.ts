import { Inject, Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { AccountApiService } from './account-api.service';
import { CLIENT_APP, ClientApp } from './client-app';
import { toApiLanguage } from './languages';
import { ConfirmEmailRequest } from './schemas/confirm-email.schema';
import { RequestPasswordResetRequest } from './schemas/request-password-reset.schema';
import { ResetPasswordRequest } from './schemas/reset-password.schema';
import { SignUpRequest } from './schemas/sign-up.schema';

/**
 * The details of a new account; its language is the current language of the UI.
 */
export type NewAccount = Omit<SignUpRequest, 'language'>;

/**
 * The account a confirmation or reset link is asked for; the running app is added by the facade.
 */
export type AccountEmail = Omit<RequestPasswordResetRequest, 'app'>;

/**
 * The account steps taken without a session: sign-up, email confirmation and password reset.
 */
@Injectable({ providedIn: 'root' })
export class AccountFacade {
  constructor(
    private readonly _accountApiService: AccountApiService,
    private readonly _translateService: TranslateService,
    @Inject(CLIENT_APP) private readonly _clientApp: ClientApp,
  ) {}

  /**
   * Creates an account with its own workspace, in the current language of the UI; the backend emails the confirmation link.
   *
   * @param account The details of the new account.
   * @returns Resolves when the sign-up is accepted; rejects with an `ApiProblemError` carrying the invalid fields.
   */
  public signUp(account: NewAccount): Promise<void> {
    return this._accountApiService.signUp({
      ...account,
      language: toApiLanguage(this._translateService.getCurrentLang()),
    });
  }

  /**
   * Confirms the email address with the values of the confirmation link.
   *
   * @param request The values of the confirmation link.
   * @returns Resolves when the address is confirmed; rejects with an `ApiProblemError` when the link is not valid.
   */
  public confirmEmail(request: ConfirmEmailRequest): Promise<void> {
    return this._accountApiService.confirmEmail(request);
  }

  /**
   * Asks for the confirmation link again, leading to the running app.
   *
   * @param account The account to confirm.
   * @returns Resolves when the request is accepted, whether or not the address has an account.
   */
  public resendEmailConfirmation(account: AccountEmail): Promise<void> {
    return this._accountApiService.resendEmailConfirmation({
      ...account,
      app: this._clientApp,
    });
  }

  /**
   * Asks for a password reset link, leading to the running app.
   *
   * @param account The account whose password is forgotten.
   * @returns Resolves when the request is accepted, whether or not the address has an account.
   */
  public requestPasswordReset(account: AccountEmail): Promise<void> {
    return this._accountApiService.requestPasswordReset({
      ...account,
      app: this._clientApp,
    });
  }

  /**
   * Sets a new password with the values of the reset link.
   *
   * @param request The values of the reset link and the new password.
   * @returns Resolves when the password has changed; rejects with an `ApiProblemError` when the link or the password is not valid.
   */
  public resetPassword(request: ResetPasswordRequest): Promise<void> {
    return this._accountApiService.resetPassword(request);
  }
}
