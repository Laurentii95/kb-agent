import * as z from 'zod';

export const CURRENT_PASSWORD_FORM = z.object({
  password: z.string().min(1, 'auth.account.validation.passwordRequired'),
});

export type CurrentPasswordForm = z.infer<typeof CURRENT_PASSWORD_FORM>;
