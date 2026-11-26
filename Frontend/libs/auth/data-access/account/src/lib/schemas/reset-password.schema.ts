import * as z from 'zod';

export const RESET_PASSWORD_REQUEST = z.object({
  userId: z.uuid(),
  token: z.string(),
  newPassword: z.string(),
});

export type ResetPasswordRequest = z.infer<typeof RESET_PASSWORD_REQUEST>;
