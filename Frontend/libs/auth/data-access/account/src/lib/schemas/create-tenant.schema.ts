import * as z from 'zod';
import { TENANT_ROLES } from './get-session.schema';

export const CREATE_TENANT_REQUEST = z.object({
  name: z.string(),
});

export type CreateTenantRequest = z.infer<typeof CREATE_TENANT_REQUEST>;

export const CREATE_TENANT_RESPONSE = z.object({
  id: z.uuid(),
  name: z.string(),
  role: z.enum(TENANT_ROLES),
});

export type CreateTenantResponse = z.infer<typeof CREATE_TENANT_RESPONSE>;
