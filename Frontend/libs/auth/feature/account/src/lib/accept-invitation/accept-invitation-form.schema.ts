import * as z from 'zod';
import { NEW_PASSWORD_FIELD } from '../new-password.schema';

export const ACCEPT_INVITATION_FORM = z
  .object({
    password: NEW_PASSWORD_FIELD,
    confirmPassword: z.string(),
  })
  .refine((form) => form.password === form.confirmPassword, {
    message: 'auth.account.validation.passwordsDiffer',
    path: ['confirmPassword'],
  });

export type AcceptInvitationForm = z.infer<typeof ACCEPT_INVITATION_FORM>;
