import * as z from 'zod';

/**
 * The roles a change of role can give: the owner role is given only by a transfer.
 */
export const ASSIGNABLE_ROLES = ['Admin', 'Member'] as const;

export const CHANGE_ROLE_FORM = z.object({
  role: z.enum(ASSIGNABLE_ROLES),
});

export type ChangeRoleForm = z.infer<typeof CHANGE_ROLE_FORM>;
