import * as z from 'zod';

export const ENABLE_TWO_FACTOR_REQUEST = z.object({
  code: z.string(),
});

export type EnableTwoFactorRequest = z.infer<typeof ENABLE_TWO_FACTOR_REQUEST>;

export const ENABLE_TWO_FACTOR_RESPONSE = z.object({
  recoveryCodes: z.array(z.string()),
});

export type EnableTwoFactorResponse = z.infer<
  typeof ENABLE_TWO_FACTOR_RESPONSE
>;
