import * as z from 'zod';
import { ACCOUNT_THEMES, LANGUAGES } from '#kb-agent/auth/data-access/account';

export const GET_PROFILE_RESPONSE = z.object({
  email: z.string(),
  language: z.enum(LANGUAGES),
  theme: z.enum(ACCOUNT_THEMES),
  twoFactorEnabled: z.boolean(),
  recoveryCodesLeft: z.int(),
});

export type GetProfileResponse = z.infer<typeof GET_PROFILE_RESPONSE>;
