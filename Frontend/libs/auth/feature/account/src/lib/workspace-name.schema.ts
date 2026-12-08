import * as z from 'zod';

const WORKSPACE_NAME_MAX_LENGTH = 200;

/**
 * The name of a workspace: not blank and within the maximum length once trimmed.
 */
export const WORKSPACE_NAME_FIELD = z
  .string()
  .trim()
  .min(1, 'auth.account.validation.workspaceNameRequired')
  .max(
    WORKSPACE_NAME_MAX_LENGTH,
    'auth.account.validation.workspaceNameTooLong',
  );
