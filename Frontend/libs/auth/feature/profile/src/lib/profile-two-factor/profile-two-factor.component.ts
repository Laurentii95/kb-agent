import { Component, OnInit, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatIcon } from '@angular/material/icon';
import { TranslatePipe } from '@ngx-translate/core';
import {
  AuthenticatorSetup,
  ProfileFacade,
} from '#kb-agent/auth/data-access/profile';
import { RecoveryCodesComponent } from '../recovery-codes/recovery-codes.component';
import { TwoFactorManageComponent } from '../two-factor-manage/two-factor-manage.component';
import { TwoFactorSetupComponent } from '../two-factor-setup/two-factor-setup.component';

/**
 * The card of the profile with the two-factor authentication of the user: its state, its setup, its changes and the
 * recovery codes just created. The card shakes when a request of the card fails.
 */
@Component({
  selector: 'kb-profile-two-factor',
  imports: [
    MatButton,
    MatCard,
    MatCardContent,
    MatIcon,
    RecoveryCodesComponent,
    TranslatePipe,
    TwoFactorManageComponent,
    TwoFactorSetupComponent,
  ],
  templateUrl: './profile-two-factor.component.html',
  styleUrl: './profile-two-factor.component.scss',
})
export class ProfileTwoFactorComponent implements OnInit {
  protected readonly profile = this._profileFacade.profile;
  protected readonly setup = signal<AuthenticatorSetup | null>(null);
  protected readonly recoveryCodes = signal<readonly string[] | null>(null);
  protected readonly shaking = signal(false);

  constructor(private readonly _profileFacade: ProfileFacade) {}

  public async ngOnInit(): Promise<void> {
    await this._profileFacade.load();
  }

  protected async startSetup(): Promise<void> {
    await this._profileFacade.setUpTwoFactor().then(
      (setup) => this.setup.set(setup),
      () => this.shaking.set(true),
    );
  }

  protected showRecoveryCodes(recoveryCodes: readonly string[]): void {
    this.setup.set(null);
    this.recoveryCodes.set(recoveryCodes);
  }

  protected cancelSetup(): void {
    this.setup.set(null);
  }

  protected hideRecoveryCodes(): void {
    this.recoveryCodes.set(null);
  }

  protected shake(): void {
    this.shaking.set(true);
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }
}
