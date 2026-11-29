import * as z from 'zod';
import { LANGUAGES } from '../languages';
import { ACCOUNT_THEMES } from '../themes';

export const TENANT_ROLES = ['Owner', 'Admin', 'Member'] as const;
export type TenantRole = (typeof TENANT_ROLES)[number];

export const GET_SESSION_RESPONSE = z.object({
  userId: z.uuid(),
  email: z.string(),
  language: z.enum(LANGUAGES),
  theme: z.enum(ACCOUNT_THEMES),
  tenantId: z.uuid(),
  tenantName: z.string(),
  tenantRole: z.enum(TENANT_ROLES),
});

export type GetSessionResponse = z.infer<typeof GET_SESSION_RESPONSE>;
