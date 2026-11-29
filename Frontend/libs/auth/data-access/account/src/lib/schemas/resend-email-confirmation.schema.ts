import * as z from 'zod';
import { CLIENT_APPS } from '../client-app';

export const RESEND_EMAIL_CONFIRMATION_REQUEST = z.object({
  email: z.string(),
  app: z.enum(CLIENT_APPS),
});

export type ResendEmailConfirmationRequest = z.infer<
  typeof RESEND_EMAIL_CONFIRMATION_REQUEST
>;
