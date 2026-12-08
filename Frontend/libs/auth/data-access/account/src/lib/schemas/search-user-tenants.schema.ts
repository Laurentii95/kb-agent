import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';
import { TENANT_ROLES } from './get-session.schema';

export const USER_TENANT_SORTS = ['NameAsc', 'NameDesc'] as const;
export type UserTenantSort = (typeof USER_TENANT_SORTS)[number];

export const SEARCH_USER_TENANTS_REQUEST = z.object({
  search: z.string().nullable(),
});

export type SearchUserTenantsRequest = z.infer<
  typeof SEARCH_USER_TENANTS_REQUEST
>;

export const USER_TENANT_RESPONSE = z.object({
  tenantId: z.uuid(),
  name: z.string(),
  role: z.enum(TENANT_ROLES),
});

export type UserTenantResponse = z.infer<typeof USER_TENANT_RESPONSE>;

export const SEARCH_USER_TENANTS_RESPONSE = pagedResponse(USER_TENANT_RESPONSE);

export type SearchUserTenantsResponse = z.infer<
  typeof SEARCH_USER_TENANTS_RESPONSE
>;
