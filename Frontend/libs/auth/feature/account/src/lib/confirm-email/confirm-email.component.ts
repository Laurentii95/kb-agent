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
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  AccountFacade,
  readAccountLink,
} from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import {
  fieldErrors,
  SERVER_ERROR_KIND,
} from '#kb-agent/shared/data-access/http';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { EMAIL_FORM, EmailForm } from '../email-form.schema';

type ConfirmationState = 'confirming' | 'confirmed' | 'invalid';

/**
 * The page the confirmation email links to: confirms the email address and, when the link is not valid, offers to
 * send a new one.
 */
@Component({
  selector: 'kb-confirm-email',
  imports: [
    AuthCardComponent,
    FormField,
    MatAnchor,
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
  templateUrl: './confirm-email.component.html',
  styleUrl: './confirm-email.component.scss',
})
export class ConfirmEmailComponent implements OnInit {
  protected readonly paths = ACCOUNT_PATHS;
  protected readonly serverError = SERVER_ERROR_KIND;
  protected readonly state = signal<ConfirmationState>('confirming');
  protected readonly failures = signal(0);
  protected readonly confirmationResent = signal(false);
  protected readonly emailForm;

  private readonly _model = signal<EmailForm>({ email: '' });

  constructor(
    private readonly _accountFacade: AccountFacade,
    private readonly _route: ActivatedRoute,
    private readonly _router: Router,
  ) {
    this.emailForm = form(this._model, (path) =>
      validateStandardSchema(path, EMAIL_FORM),
    );
  }

  public ngOnInit(): void {
    void this._confirm();
  }

  protected async resend(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.emailForm, () => this._resend());
  }

  private async _confirm(): Promise<void> {
    const link = readAccountLink(this._route.snapshot.fragment);
    await this._router.navigate([], {
      relativeTo: this._route,
      replaceUrl: true,
    });
    if (link === null) {
      this.state.set('invalid');
      return;
    }
    await this._accountFacade.confirmEmail(link).then(
      () => this.state.set('confirmed'),
      () => this.state.set('invalid'),
    );
  }

  private async _resend(): Promise<TreeValidationResult> {
    return this._accountFacade
      .resendEmailConfirmation({ email: this._model().email.trim() })
      .then(
        () => this._showResent(),
        (error: Error) => this._fail(error),
      );
  }

  private _showResent(): undefined {
    this.confirmationResent.set(true);
    return undefined;
  }

  private _fail(error: Error): TreeValidationResult {
    this.failures.update((failures) => failures + 1);
    return fieldErrors(error, this.emailForm);
  }
}
