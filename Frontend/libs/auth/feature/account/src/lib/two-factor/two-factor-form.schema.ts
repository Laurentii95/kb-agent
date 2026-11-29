import * as z from 'zod';

export const TWO_FACTOR_FORM = z.object({
  code: z.string().trim().min(1, 'auth.account.validation.codeRequired'),
});

export type TwoFactorForm = z.infer<typeof TWO_FACTOR_FORM>;
