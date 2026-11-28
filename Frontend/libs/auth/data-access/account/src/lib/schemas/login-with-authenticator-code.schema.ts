import * as z from 'zod';

export const LOGIN_WITH_AUTHENTICATOR_CODE_REQUEST = z.object({
  code: z.string(),
});

export type LoginWithAuthenticatorCodeRequest = z.infer<
  typeof LOGIN_WITH_AUTHENTICATOR_CODE_REQUEST
>;
