import * as z from 'zod';
import { INVITATION_RESPONSE, TENANT_ROLES } from './invitation.schema';

export const CREATE_INVITATION_REQUEST = z.object({
  email: z.string(),
  role: z.enum(TENANT_ROLES),
});

export type CreateInvitationRequest = z.infer<typeof CREATE_INVITATION_REQUEST>;

export const CREATE_INVITATION_RESPONSE = INVITATION_RESPONSE;

export type CreateInvitationResponse = z.infer<
  typeof CREATE_INVITATION_RESPONSE
>;
