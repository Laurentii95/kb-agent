import * as z from 'zod';
import { LANGUAGES } from '../languages';
import { ACCOUNT_THEMES } from '../themes';

export const TENANT_ROLES = ['Owner', 'Admin', 'Member'] as const;
export type TenantRole = (typeof TENANT_ROLES)[number];

export const ACTIVE_TENANT_RESPONSE = z.object({
  id: z.uuid(),
  name: z.string(),
  role: z.enum(TENANT_ROLES),
});

export const GET_SESSION_RESPONSE = z.object({
  userId: z.uuid(),
  email: z.string(),
  language: z.enum(LANGUAGES),
  theme: z.enum(ACCOUNT_THEMES),
  tenant: ACTIVE_TENANT_RESPONSE.nullable(),
});

export type GetSessionResponse = z.infer<typeof GET_SESSION_RESPONSE>;
