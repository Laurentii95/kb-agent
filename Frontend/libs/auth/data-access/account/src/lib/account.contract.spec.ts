import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { CONFIRM_EMAIL_REQUEST } from './schemas/confirm-email.schema';
import { GET_SESSION_RESPONSE } from './schemas/get-session.schema';
import { LOGIN_REQUEST, LOGIN_RESPONSE } from './schemas/login.schema';
import { LOGIN_WITH_AUTHENTICATOR_CODE_REQUEST } from './schemas/login-with-authenticator-code.schema';
import { LOGIN_WITH_RECOVERY_CODE_REQUEST } from './schemas/login-with-recovery-code.schema';
import { REQUEST_PASSWORD_RESET_REQUEST } from './schemas/request-password-reset.schema';
import { RESEND_EMAIL_CONFIRMATION_REQUEST } from './schemas/resend-email-confirmation.schema';
import { RESET_PASSWORD_REQUEST } from './schemas/reset-password.schema';
import {
  SEARCH_USER_TENANTS_REQUEST,
  SEARCH_USER_TENANTS_RESPONSE,
} from './schemas/search-user-tenants.schema';
import { SIGN_UP_REQUEST } from './schemas/sign-up.schema';

describe('Account contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Account', {
        SignUp: { request: SIGN_UP_REQUEST },
        ConfirmEmail: { request: CONFIRM_EMAIL_REQUEST },
        ResendEmailConfirmation: { request: RESEND_EMAIL_CONFIRMATION_REQUEST },
        Login: { request: LOGIN_REQUEST, response: LOGIN_RESPONSE },
        LoginWithAuthenticatorCode: {
          request: LOGIN_WITH_AUTHENTICATOR_CODE_REQUEST,
        },
        LoginWithRecoveryCode: { request: LOGIN_WITH_RECOVERY_CODE_REQUEST },
        Logout: {},
        GetSession: { response: GET_SESSION_RESPONSE },
        SearchUserTenants: {
          request: SEARCH_USER_TENANTS_REQUEST,
          response: SEARCH_USER_TENANTS_RESPONSE,
        },
        SwitchTenant: {},
        RequestPasswordReset: { request: REQUEST_PASSWORD_RESET_REQUEST },
        ResetPassword: { request: RESET_PASSWORD_REQUEST },
      }),
    ).toEqual([]);
  });
});
