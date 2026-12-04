import { Component, Inject, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  AccountFacade,
  CLIENT_APP,
  ClientApp,
  SessionFacade,
} from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import {
  fieldErrors,
  hasErrorCode,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import {
  ACCOUNT_PATHS,
  returnUrlFrom,
} from '#kb-agent/auth/feature/account/routing';
import { LOGIN_FORM, LoginForm } from './login-form.schema';

const EMAIL_NOT_CONFIRMED = 'accounts.email_not_confirmed';

/**
 * The login page: signs in with email and password, continuing to the second factor when the account requires it,
 * and offers to send the confirmation link again when the email address is not confirmed yet.
 */
@Component({
  selector: 'kb-login',
  imports: [
    AuthCardComponent,
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly loginForm;
  protected readonly failures = signal(0);
  protected readonly emailNotConfirmed = signal(false);
  protected readonly confirmationResent = signal(false);
  protected readonly signUpOffered: boolean;

  private readonly _model = signal<LoginForm>({ email: '', password: '' });

  constructor(
    private readonly _sessionFacade: SessionFacade,
    private readonly _accountFacade: AccountFacade,
    private readonly _router: Router,
    private readonly _route: ActivatedRoute,
    @Inject(CLIENT_APP) clientApp: ClientApp,
  ) {
    this.signUpOffered = clientApp === 'Admin';
    this.loginForm = form(this._model, (path) =>
      validateStandardSchema(path, LOGIN_FORM),
    );
  }

  protected async login(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.loginForm, () => this._signIn());
  }

  protected async resendConfirmation(): Promise<void> {
    await this._accountFacade
      .resendEmailConfirmation({ email: this._model().email.trim() })
      .then(
        () => this.confirmationResent.set(true),
        () => this.failures.update((failures) => failures + 1),
      );
  }

  private async _signIn(): Promise<TreeValidationResult> {
    this.emailNotConfirmed.set(false);
    this.confirmationResent.set(false);
    return this._sessionFacade
      .login({
        email: this._model().email.trim(),
        password: this._model().password,
      })
      .then(
        (twoFactorRequired) => this._continue(twoFactorRequired),
        (error: Error) => this._fail(error),
      );
  }

  private async _continue(twoFactorRequired: boolean): Promise<undefined> {
    await this._router.navigateByUrl(
      twoFactorRequired
        ? this._twoFactorUrl()
        : returnUrlFrom(this._route.snapshot.queryParamMap),
    );
    return undefined;
  }

  private _twoFactorUrl(): string {
    return this._router.serializeUrl(
      this._router.createUrlTree([ACCOUNT_PATHS.twoFactor], {
        queryParamsHandling: 'preserve',
      }),
    );
  }

  private _fail(error: Error): TreeValidationResult {
    this.failures.update((failures) => failures + 1);
    this.emailNotConfirmed.set(hasErrorCode(error, EMAIL_NOT_CONFIRMED));
    return fieldErrors(error, this.loginForm);
  }
}
