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
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { AccountFacade } from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import {
  fieldErrors,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { EMAIL_FORM, EmailForm } from '../email-form.schema';

/**
 * The page to ask for a password reset link, with the same answer whether or not the address has an account.
 */
@Component({
  selector: 'kb-forgot-password',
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
  templateUrl: './forgot-password.component.html',
  styleUrl: './forgot-password.component.scss',
})
export class ForgotPasswordComponent {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly emailForm;
  protected readonly failures = signal(0);
  protected readonly sent = signal(false);

  private readonly _model = signal<EmailForm>({ email: '' });

  constructor(private readonly _accountFacade: AccountFacade) {
    this.emailForm = form(this._model, (path) =>
      validateStandardSchema(path, EMAIL_FORM),
    );
  }

  protected async requestLink(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.emailForm, () => this._requestLink());
  }

  private async _requestLink(): Promise<TreeValidationResult> {
    return this._accountFacade
      .requestPasswordReset({ email: this._model().email.trim() })
      .then(
        () => this._showSent(),
        (error: Error) => this._fail(error),
      );
  }

  private _showSent(): undefined {
    this.sent.set(true);
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    this.failures.update((failures) => failures + 1);
    return fieldErrors(error, this.emailForm);
  }
}
