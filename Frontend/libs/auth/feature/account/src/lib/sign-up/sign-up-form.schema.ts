import * as z from 'zod';
import { NEW_PASSWORD_FIELD } from '../new-password.schema';

const EMAIL_MAX_LENGTH = 256;
const WORKSPACE_NAME_MAX_LENGTH = 200;

export const SIGN_UP_FORM = z.object({
  email: z
    .email('auth.account.validation.emailInvalid')
    .max(EMAIL_MAX_LENGTH, 'auth.account.validation.emailInvalid'),
  password: NEW_PASSWORD_FIELD,
  workspaceName: z
    .string()
    .trim()
    .min(1, 'auth.account.validation.workspaceNameRequired')
    .max(
      WORKSPACE_NAME_MAX_LENGTH,
      'auth.account.validation.workspaceNameTooLong',
    ),
});

export type SignUpForm = z.infer<typeof SIGN_UP_FORM>;
