import * as z from 'zod';

const PASSWORD_MIN_LENGTH = 12;
const PASSWORD_MAX_LENGTH = 128;
const PASSWORD_POLICY_KEY = 'auth.account.validation.passwordPolicy';

/**
 * The rules of a new password, mirrored from the backend password policy for immediate feedback.
 */
export const NEW_PASSWORD_FIELD = z
  .string()
  .min(PASSWORD_MIN_LENGTH, PASSWORD_POLICY_KEY)
  .max(PASSWORD_MAX_LENGTH, PASSWORD_POLICY_KEY)
  .regex(/\p{Ll}/u, PASSWORD_POLICY_KEY)
  .regex(/\p{Lu}/u, PASSWORD_POLICY_KEY)
  .regex(/\p{Nd}/u, PASSWORD_POLICY_KEY);
