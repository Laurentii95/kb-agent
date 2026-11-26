import * as z from 'zod';

export const LOGIN_FORM = z.object({
  email: z.string().trim().min(1, 'auth.account.validation.emailRequired'),
  password: z.string().min(1, 'auth.account.validation.passwordRequired'),
});

export type LoginForm = z.infer<typeof LOGIN_FORM>;
