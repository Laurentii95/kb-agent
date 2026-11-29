import { Injectable, Signal, signal } from '@angular/core';
import { ProfileApiService } from './profile-api.service';
import { DisableTwoFactorRequest } from './schemas/disable-two-factor.schema';
import { EnableTwoFactorRequest } from './schemas/enable-two-factor.schema';
import { GetProfileResponse } from './schemas/get-profile.schema';
import { RenewRecoveryCodesRequest } from './schemas/renew-recovery-codes.schema';
import { SetUpTwoFactorResponse } from './schemas/set-up-two-factor.schema';

/**
 * The profile of the signed-in user: their preferences and the state of two-factor authentication.
 */
export type Profile = GetProfileResponse;

/**
 * What the user needs to add the account to an authenticator app.
 */
export type AuthenticatorSetup = SetUpTwoFactorResponse;

/**
 * The profile of the signed-in user and the management of their two-factor authentication.
 */
@Injectable({ providedIn: 'root' })
export class ProfileFacade {
  /**
   * The profile, or `null` before it is loaded.
   */
  public readonly profile: Signal<Profile | null>;

  private readonly _profile = signal<Profile | null>(null);

  constructor(private readonly _profileApiService: ProfileApiService) {
    this.profile = this._profile.asReadonly();
  }

  /**
   * Reads the profile from the backend.
   *
   * @returns Resolves when the profile is loaded.
   */
  public async load(): Promise<void> {
    await this._reload();
  }

  /**
   * Creates a new authenticator key; two-factor authentication stays disabled until a code of the app is sent.
   *
   * @returns The key and the URI to show as a QR code.
   */
  public setUpTwoFactor(): Promise<AuthenticatorSetup> {
    return this._profileApiService.setUpTwoFactor();
  }

  /**
   * Enables two-factor authentication with a code of the authenticator app just set up, and reloads the profile.
   *
   * @param request The code of the authenticator app.
   * @returns The recovery codes, shown only this once; rejects with an `ApiProblemError` when the code is refused.
   */
  public async enableTwoFactor(
    request: EnableTwoFactorRequest,
  ): Promise<readonly string[]> {
    const { recoveryCodes } =
      await this._profileApiService.enableTwoFactor(request);
    await this._reload();
    return recoveryCodes;
  }

  /**
   * Disables two-factor authentication and reloads the profile.
   *
   * @param request The current password of the user.
   * @returns Resolves when two-factor authentication is disabled; rejects with an `ApiProblemError` when the password
   * is refused.
   */
  public async disableTwoFactor(
    request: DisableTwoFactorRequest,
  ): Promise<void> {
    await this._profileApiService.disableTwoFactor(request);
    await this._reload();
  }

  /**
   * Replaces the recovery codes with a new set and reloads the profile.
   *
   * @param request The current password of the user.
   * @returns The new recovery codes, shown only this once; rejects with an `ApiProblemError` when the password is
   * refused.
   */
  public async renewRecoveryCodes(
    request: RenewRecoveryCodesRequest,
  ): Promise<readonly string[]> {
    const { recoveryCodes } =
      await this._profileApiService.renewRecoveryCodes(request);
    await this._reload();
    return recoveryCodes;
  }

  private async _reload(): Promise<void> {
    this._profile.set(await this._profileApiService.getProfile());
  }
}
