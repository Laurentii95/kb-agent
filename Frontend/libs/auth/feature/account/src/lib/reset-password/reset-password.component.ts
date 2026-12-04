import { Component, OnInit, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  TreeValidationResult,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatAnchor, MatButton } from '@angular/material/button';
import {
  MatError,
  MatFormField,
  MatHint,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  AccountFacade,
  AccountLink,
  readAccountLink,
} from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import {
  fieldErrors,
  hasErrorCode,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import {
  RESET_PASSWORD_FORM,
  ResetPasswordForm,
} from './reset-password-form.schema';

const RESET_LINK_INVALID = 'accounts.reset_link_invalid';

type ResetState = 'choosing' | 'done' | 'invalid';

/**
 * The page the password reset email links to: sets a new password and, when the link is not valid, offers to ask for
 * a new one.
 */
@Component({
  selector: 'kb-reset-password',
  imports: [
    AuthCardComponent,
    FormField,
    MatAnchor,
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
  templateUrl: './reset-password.component.html',
  styleUrl: './reset-password.component.scss',
})
export class ResetPasswordComponent implements OnInit {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly state = signal<ResetState>('choosing');
  protected readonly failures = signal(0);
  protected readonly passwordForm;

  private readonly _model = signal<ResetPasswordForm>({
    newPassword: '',
    confirmPassword: '',
  });
  private _link: AccountLink | null = null;

  constructor(
    private readonly _accountFacade: AccountFacade,
    private readonly _route: ActivatedRoute,
    private readonly _router: Router,
  ) {
    this.passwordForm = form(this._model, (path) =>
      validateStandardSchema(path, RESET_PASSWORD_FORM),
    );
  }

  public ngOnInit(): void {
    void this._readLink();
  }

  protected async resetPassword(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.passwordForm, () => this._resetPassword());
  }

  private async _readLink(): Promise<void> {
    this._link = readAccountLink(this._route.snapshot.fragment);
    await this._router.navigate([], {
      relativeTo: this._route,
      replaceUrl: true,
    });
    if (this._link === null) {
      this.state.set('invalid');
    }
  }

  private async _resetPassword(): Promise<TreeValidationResult> {
    if (this._link === null) {
      return undefined;
    }
    return this._accountFacade
      .resetPassword({ ...this._link, newPassword: this._model().newPassword })
      .then(
        () => this._showDone(),
        (error: Error) => this._fail(error),
      );
  }

  private _showDone(): undefined {
    this.state.set('done');
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    if (hasErrorCode(error, RESET_LINK_INVALID)) {
      this.state.set('invalid');
      return undefined;
    }
    this.failures.update((failures) => failures + 1);
    return fieldErrors(error, this.passwordForm);
  }
}
