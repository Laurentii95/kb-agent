import * as z from 'zod';

export const CONFIRM_EMAIL_REQUEST = z.object({
  userId: z.uuid(),
  token: z.string(),
});

export type ConfirmEmailRequest = z.infer<typeof CONFIRM_EMAIL_REQUEST>;
