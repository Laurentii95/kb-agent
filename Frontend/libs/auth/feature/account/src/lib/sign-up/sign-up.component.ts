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
  MatHint,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AccountFacade } from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import {
  fieldErrors,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { SIGN_UP_FORM, SignUpForm } from './sign-up-form.schema';

/**
 * The sign-up page: creates an account with its own workspace, then asks to open the emailed link and offers to send
 * it again.
 */
@Component({
  selector: 'kb-sign-up',
  imports: [
    AuthCardComponent,
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatHint,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './sign-up.component.html',
  styleUrl: './sign-up.component.scss',
})
export class SignUpComponent {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly signUpForm;
  protected readonly failures = signal(0);
  protected readonly sentTo = signal<string | null>(null);
  protected readonly confirmationResent = signal(false);

  private readonly _model = signal<SignUpForm>({
    email: '',
    password: '',
    workspaceName: '',
  });

  constructor(private readonly _accountFacade: AccountFacade) {
    this.signUpForm = form(this._model, (path) =>
      validateStandardSchema(path, SIGN_UP_FORM),
    );
  }

  protected async signUp(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.signUpForm, () => this._createAccount());
  }

  protected async resendConfirmation(email: string): Promise<void> {
    await this._accountFacade.resendEmailConfirmation({ email }).then(
      () => this.confirmationResent.set(true),
      () => this._countFailure(),
    );
  }

  private async _createAccount(): Promise<TreeValidationResult> {
    const email = this._model().email.trim();
    return this._accountFacade
      .signUp({
        email,
        password: this._model().password,
        workspaceName: this._model().workspaceName.trim(),
      })
      .then(
        () => this._showSentTo(email),
        (error: Error) => this._fail(error),
      );
  }

  private _showSentTo(email: string): undefined {
    this.sentTo.set(email);
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    this._countFailure();
    return fieldErrors(error, this.signUpForm);
  }

  private _countFailure(): void {
    this.failures.update((failures) => failures + 1);
  }
}
