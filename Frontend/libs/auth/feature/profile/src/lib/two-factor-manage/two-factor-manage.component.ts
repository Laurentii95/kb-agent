import { Component, output, signal } from '@angular/core';
import {
  form,
  FormField,
  submit,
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
import { TranslatePipe } from '@ngx-translate/core';
import { ProfileFacade } from '#kb-agent/auth/data-access/profile';
import {
  CURRENT_PASSWORD_FORM,
  CurrentPasswordForm,
} from './current-password-form.schema';

/**
 * The changes of an enabled two-factor authentication, confirmed with the current password: new recovery codes, or
 * two-factor authentication disabled.
 */
@Component({
  selector: 'kb-two-factor-manage',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    TranslatePipe,
  ],
  templateUrl: './two-factor-manage.component.html',
  styleUrl: './two-factor-manage.component.scss',
})
export class TwoFactorManageComponent {
  /**
   * Emits the new recovery codes once they are renewed.
   */
  public readonly renewed = output<readonly string[]>();

  /**
   * Emits when the password is refused.
   */
  public readonly failed = output();

  protected readonly passwordForm;

  private readonly _model = signal<CurrentPasswordForm>({ password: '' });

  constructor(private readonly _profileFacade: ProfileFacade) {
    this.passwordForm = form(this._model, (path) =>
      validateStandardSchema(path, CURRENT_PASSWORD_FORM),
    );
  }

  protected async renewRecoveryCodes(): Promise<void> {
    await submit(this.passwordForm, () => this._renewRecoveryCodes());
  }

  protected async disable(): Promise<void> {
    await submit(this.passwordForm, () => this._disable());
  }

  private async _renewRecoveryCodes(): Promise<undefined> {
    await this._profileFacade
      .renewRecoveryCodes({ password: this._model().password })
      .then(
        (recoveryCodes) => this.renewed.emit(recoveryCodes),
        () => this.failed.emit(),
      );
    return undefined;
  }

  private async _disable(): Promise<undefined> {
    await this._profileFacade
      .disableTwoFactor({ password: this._model().password })
      .catch(() => this.failed.emit());
    return undefined;
  }
}
