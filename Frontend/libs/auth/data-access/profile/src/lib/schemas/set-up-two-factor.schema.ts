import * as z from 'zod';

export const SET_UP_TWO_FACTOR_RESPONSE = z.object({
  key: z.string(),
  authenticatorUri: z.string(),
});

export type SetUpTwoFactorResponse = z.infer<typeof SET_UP_TWO_FACTOR_RESPONSE>;
