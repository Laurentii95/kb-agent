import * as z from 'zod';
import { ACCOUNT_THEMES, LANGUAGES } from '#kb-agent/auth/data-access/account';

export const UPDATE_PROFILE_REQUEST = z.object({
  language: z.enum(LANGUAGES),
  theme: z.enum(ACCOUNT_THEMES),
});

export type UpdateProfileRequest = z.infer<typeof UPDATE_PROFILE_REQUEST>;
