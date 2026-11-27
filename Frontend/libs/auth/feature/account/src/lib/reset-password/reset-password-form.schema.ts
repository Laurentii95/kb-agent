import * as z from 'zod';
import { NEW_PASSWORD_FIELD } from '../new-password.schema';

export const RESET_PASSWORD_FORM = z
  .object({
    newPassword: NEW_PASSWORD_FIELD,
    confirmPassword: z.string(),
  })
  .refine((form) => form.newPassword === form.confirmPassword, {
    message: 'auth.account.validation.passwordsDiffer',
    path: ['confirmPassword'],
  });

export type ResetPasswordForm = z.infer<typeof RESET_PASSWORD_FORM>;
