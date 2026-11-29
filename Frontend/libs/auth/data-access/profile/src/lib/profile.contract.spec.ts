import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { DISABLE_TWO_FACTOR_REQUEST } from './schemas/disable-two-factor.schema';
import {
  ENABLE_TWO_FACTOR_REQUEST,
  ENABLE_TWO_FACTOR_RESPONSE,
} from './schemas/enable-two-factor.schema';
import { GET_PROFILE_RESPONSE } from './schemas/get-profile.schema';
import {
  RENEW_RECOVERY_CODES_REQUEST,
  RENEW_RECOVERY_CODES_RESPONSE,
} from './schemas/renew-recovery-codes.schema';
import { SET_UP_TWO_FACTOR_RESPONSE } from './schemas/set-up-two-factor.schema';
import { UPDATE_PROFILE_REQUEST } from './schemas/update-profile.schema';

describe('Profile contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Profile', {
        GetProfile: { response: GET_PROFILE_RESPONSE },
        UpdateProfile: { request: UPDATE_PROFILE_REQUEST },
        SetUpTwoFactor: { response: SET_UP_TWO_FACTOR_RESPONSE },
        EnableTwoFactor: {
          request: ENABLE_TWO_FACTOR_REQUEST,
          response: ENABLE_TWO_FACTOR_RESPONSE,
        },
        DisableTwoFactor: { request: DISABLE_TWO_FACTOR_REQUEST },
        RenewRecoveryCodes: {
          request: RENEW_RECOVERY_CODES_REQUEST,
          response: RENEW_RECOVERY_CODES_RESPONSE,
        },
      }),
    ).toEqual([]);
  });
});
