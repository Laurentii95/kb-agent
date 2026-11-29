import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import { DisableTwoFactorRequest } from './schemas/disable-two-factor.schema';
import {
  ENABLE_TWO_FACTOR_RESPONSE,
  EnableTwoFactorRequest,
  EnableTwoFactorResponse,
} from './schemas/enable-two-factor.schema';
import {
  GET_PROFILE_RESPONSE,
  GetProfileResponse,
} from './schemas/get-profile.schema';
import {
  RENEW_RECOVERY_CODES_RESPONSE,
  RenewRecoveryCodesRequest,
  RenewRecoveryCodesResponse,
} from './schemas/renew-recovery-codes.schema';
import {
  SET_UP_TWO_FACTOR_RESPONSE,
  SetUpTwoFactorResponse,
} from './schemas/set-up-two-factor.schema';
import { UpdateProfileRequest } from './schemas/update-profile.schema';

const PROFILE_ROUTE_GROUP = '/profile';

/**
 * Calls the endpoints of the backend profile route group.
 */
@Injectable({ providedIn: 'root' })
export class ProfileApiService extends BackendHttpService {
  constructor() {
    super(PROFILE_ROUTE_GROUP);
  }

  /**
   * Reads the profile of the signed-in user.
   *
   * @returns The preferences and the state of two-factor authentication.
   */
  public getProfile(): Promise<GetProfileResponse> {
    return this.get('', GET_PROFILE_RESPONSE);
  }

  /**
   * Saves the preferences of the signed-in user.
   *
   * @param request The language and the color theme.
   * @returns Resolves when the preferences are saved.
   */
  public updateProfile(request: UpdateProfileRequest): Promise<void> {
    return this.put('', request, NO_CONTENT);
  }

  /**
   * Creates a new authenticator key, to add to an authenticator app.
   *
   * @returns The key and the URI shown as a QR code.
   */
  public setUpTwoFactor(): Promise<SetUpTwoFactorResponse> {
    return this.post('/two-factor/setup', {}, SET_UP_TWO_FACTOR_RESPONSE);
  }

  /**
   * Enables two-factor authentication with a code of the authenticator app just set up.
   *
   * @param request The code of the authenticator app.
   * @returns The recovery codes, shown only this once.
   */
  public enableTwoFactor(
    request: EnableTwoFactorRequest,
  ): Promise<EnableTwoFactorResponse> {
    return this.post('/two-factor/enable', request, ENABLE_TWO_FACTOR_RESPONSE);
  }

  /**
   * Disables two-factor authentication.
   *
   * @param request The current password of the user.
   * @returns Resolves when two-factor authentication is disabled.
   */
  public disableTwoFactor(request: DisableTwoFactorRequest): Promise<void> {
    return this.post('/two-factor/disable', request, NO_CONTENT);
  }

  /**
   * Replaces the recovery codes with a new set.
   *
   * @param request The current password of the user.
   * @returns The new recovery codes, shown only this once.
   */
  public renewRecoveryCodes(
    request: RenewRecoveryCodesRequest,
  ): Promise<RenewRecoveryCodesResponse> {
    return this.post(
      '/two-factor/renew-recovery-codes',
      request,
      RENEW_RECOVERY_CODES_RESPONSE,
    );
  }
}
