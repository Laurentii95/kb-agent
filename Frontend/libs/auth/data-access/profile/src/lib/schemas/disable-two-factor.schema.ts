import * as z from 'zod';

export const DISABLE_TWO_FACTOR_REQUEST = z.object({
  password: z.string(),
});

export type DisableTwoFactorRequest = z.infer<
  typeof DISABLE_TWO_FACTOR_REQUEST
>;
