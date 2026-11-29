import { Component, input, linkedSignal, output, signal } from '@angular/core';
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
import {
  AuthenticatorSetup,
  ProfileFacade,
} from '#kb-agent/auth/data-access/profile';
import { QrCodeComponent } from '#kb-agent/shared/ui/qr-code';
import {
  TWO_FACTOR_CODE_FORM,
  TwoFactorCodeForm,
} from './two-factor-code-form.schema';

const KEY_GROUP = /.{1,4}/g;
const KEY_GROUP_SEPARATOR = ' ';

function formatKey(setup: AuthenticatorSetup): string {
  return (setup.key.toLowerCase().match(KEY_GROUP) ?? []).join(
    KEY_GROUP_SEPARATOR,
  );
}

/**
 * The setup of an authenticator app: the QR code and the key of the account, then the code of the app that enables
 * two-factor authentication.
 */
@Component({
  selector: 'kb-two-factor-setup',
  imports: [
    FormField,
    MatButton,
    MatError,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    QrCodeComponent,
    TranslatePipe,
  ],
  templateUrl: './two-factor-setup.component.html',
  styleUrl: './two-factor-setup.component.scss',
})
export class TwoFactorSetupComponent {
  /**
   * The new authenticator key, with its URI.
   */
  public readonly setup = input.required<AuthenticatorSetup>();

  /**
   * Emits the recovery codes once two-factor authentication is enabled.
   */
  public readonly enabled = output<readonly string[]>();

  /**
   * Emits when the user gives up the setup.
   */
  public readonly cancelled = output();

  /**
   * Emits when the code is refused.
   */
  public readonly failed = output();

  protected readonly formattedKey = linkedSignal({
    source: this.setup,
    computation: formatKey,
  });
  protected readonly codeForm;

  private readonly _model = signal<TwoFactorCodeForm>({ code: '' });

  constructor(private readonly _profileFacade: ProfileFacade) {
    this.codeForm = form(this._model, (path) =>
      validateStandardSchema(path, TWO_FACTOR_CODE_FORM),
    );
  }

  protected async enable(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.codeForm, () => this._enable());
  }

  private async _enable(): Promise<undefined> {
    await this._profileFacade
      .enableTwoFactor({ code: this._model().code.trim() })
      .then(
        (recoveryCodes) => this.enabled.emit(recoveryCodes),
        () => this.failed.emit(),
      );
    return undefined;
  }
}
