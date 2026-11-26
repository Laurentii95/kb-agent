import * as z from 'zod';

export const RESEND_EMAIL_CONFIRMATION_REQUEST = z.object({
  email: z.string(),
});

export type ResendEmailConfirmationRequest = z.infer<
  typeof RESEND_EMAIL_CONFIRMATION_REQUEST
>;
