import * as z from 'zod';

export const TENANT_ROLES = ['Owner', 'Admin', 'Member'] as const;
export type TenantRole = (typeof TENANT_ROLES)[number];

export const INVITATION_STATUSES = [
  'Pending',
  'Accepted',
  'Revoked',
  'Expired',
] as const;
export type InvitationStatus = (typeof INVITATION_STATUSES)[number];

export const INVITATION_RESPONSE = z.object({
  id: z.uuid(),
  email: z.string(),
  role: z.enum(TENANT_ROLES),
  status: z.enum(INVITATION_STATUSES),
  createdAt: z.iso.datetime({ offset: true }),
  expiresAt: z.iso.datetime({ offset: true }),
});

export type InvitationResponse = z.infer<typeof INVITATION_RESPONSE>;
