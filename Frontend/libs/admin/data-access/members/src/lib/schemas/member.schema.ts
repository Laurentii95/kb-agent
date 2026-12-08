import * as z from 'zod';

export const TENANT_ROLES = ['Owner', 'Admin', 'Member'] as const;
export type TenantRole = (typeof TENANT_ROLES)[number];

export const MEMBER_RESPONSE = z.object({
  id: z.uuid(),
  email: z.string(),
  role: z.enum(TENANT_ROLES),
  joinedAt: z.iso.datetime({ offset: true }),
  canChangeRole: z.boolean(),
  canRemove: z.boolean(),
  canTransferOwnership: z.boolean(),
  canChangeLlmAccess: z.boolean(),
});

export type MemberResponse = z.infer<typeof MEMBER_RESPONSE>;
