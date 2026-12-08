import * as z from 'zod';
import { TENANT_ROLES } from './get-session.schema';

export const INSPECT_INVITATION_REQUEST = z.object({
  tenantId: z.uuid(),
  token: z.string(),
});

export type InspectInvitationRequest = z.infer<
  typeof INSPECT_INVITATION_REQUEST
>;

export const INSPECT_INVITATION_RESPONSE = z.object({
  tenantName: z.string(),
  email: z.string(),
  role: z.enum(TENANT_ROLES),
  expiresAt: z.iso.datetime({ offset: true }),
  accountExists: z.boolean(),
});

export type InspectInvitationResponse = z.infer<
  typeof INSPECT_INVITATION_RESPONSE
>;
