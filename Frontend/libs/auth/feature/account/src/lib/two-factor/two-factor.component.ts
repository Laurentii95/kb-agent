import { Component, signal } from '@angular/core';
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
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import {
  ACCOUNT_PATHS,
  returnUrlFrom,
} from '#kb-agent/auth/feature/account/routing';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import {
  fieldErrors,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import { TWO_FACTOR_FORM, TwoFactorForm } from './two-factor-form.schema';

/**
 * The second step of a sign-in with two-factor authentication: a code of the authenticator app, or one of the
 * recovery codes when the app is not at hand.
 */
@Component({
  selector: 'kb-two-factor',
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
  templateUrl: './two-factor.component.html',
  styleUrl: './two-factor.component.scss',
})
export class TwoFactorComponent {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly codeForm;
  protected readonly failures = signal(0);
  protected readonly recoveryMode;

  private readonly _model = signal<TwoFactorForm>({ code: '' });
  private readonly _recoveryMode = signal(false);

  constructor(
    private readonly _sessionFacade: SessionFacade,
    private readonly _router: Router,
    private readonly _route: ActivatedRoute,
  ) {
    this.recoveryMode = this._recoveryMode.asReadonly();
    this.codeForm = form(this._model, (path) =>
      validateStandardSchema(path, TWO_FACTOR_FORM),
    );
  }

  protected async verify(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.codeForm, () => this._verify());
  }

  protected toggleRecoveryMode(): void {
    this._recoveryMode.update((recoveryMode) => !recoveryMode);
    this._model.set({ code: '' });
  }

  private async _verify(): Promise<TreeValidationResult> {
    const code = this._model().code.trim();
    const verification = this._recoveryMode()
      ? this._sessionFacade.loginWithRecoveryCode({ recoveryCode: code })
      : this._sessionFacade.loginWithAuthenticatorCode({ code });
    return verification.then(
      () => this._continue(),
      (error: Error) => this._fail(error),
    );
  }

  private async _continue(): Promise<undefined> {
    await this._router.navigateByUrl(
      returnUrlFrom(this._route.snapshot.queryParamMap),
    );
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    this.failures.update((failures) => failures + 1);
    return fieldErrors(error, this.codeForm);
  }
}
