import * as z from 'zod';
import { LANGUAGES } from '../languages';

export const TENANT_ROLES = ['Owner', 'Admin', 'Member'] as const;
export type TenantRole = (typeof TENANT_ROLES)[number];

export const ACCOUNT_THEMES = ['System', 'Light', 'Dark'] as const;
export type AccountTheme = (typeof ACCOUNT_THEMES)[number];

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
