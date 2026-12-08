import * as z from 'zod';

const EMAIL_MAX_LENGTH = 256;

/**
 * The roles an invitation can grant.
 */
export const INVITABLE_ROLES = ['Admin', 'Member'] as const;

export const INVITATION_FORM = z.object({
  email: z
    .email('admin.invitations.validation.emailInvalid')
    .max(EMAIL_MAX_LENGTH, 'admin.invitations.validation.emailInvalid'),
  role: z.enum(INVITABLE_ROLES),
});

export type InvitationForm = z.infer<typeof INVITATION_FORM>;
