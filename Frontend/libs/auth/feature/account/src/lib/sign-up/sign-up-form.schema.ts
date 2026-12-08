import * as z from 'zod';
import { NEW_PASSWORD_FIELD } from '../new-password.schema';
import { WORKSPACE_NAME_FIELD } from '../workspace-name.schema';

const EMAIL_MAX_LENGTH = 256;

export const SIGN_UP_FORM = z.object({
  email: z
    .email('auth.account.validation.emailInvalid')
    .max(EMAIL_MAX_LENGTH, 'auth.account.validation.emailInvalid'),
  password: NEW_PASSWORD_FIELD,
  workspaceName: WORKSPACE_NAME_FIELD,
});

export type SignUpForm = z.infer<typeof SIGN_UP_FORM>;
