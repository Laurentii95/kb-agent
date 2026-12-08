import * as z from 'zod';
import { LANGUAGES } from '../languages';

export const ACCEPT_INVITATION_REQUEST = z.object({
  tenantId: z.uuid(),
  token: z.string(),
  password: z.string().nullable(),
  language: z.enum(LANGUAGES),
});

export type AcceptInvitationRequest = z.infer<typeof ACCEPT_INVITATION_REQUEST>;
