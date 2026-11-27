import * as z from 'zod';

const EMAIL_MAX_LENGTH = 256;

export const EMAIL_FORM = z.object({
  email: z
    .email('auth.account.validation.emailInvalid')
    .max(EMAIL_MAX_LENGTH, 'auth.account.validation.emailInvalid'),
});

export type EmailForm = z.infer<typeof EMAIL_FORM>;
