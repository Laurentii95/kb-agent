import * as z from 'zod';
import { TENANT_ROLES } from './member.schema';

export const CHANGE_MEMBER_ROLE_REQUEST = z.object({
  role: z.enum(TENANT_ROLES),
});

export type ChangeMemberRoleRequest = z.infer<
  typeof CHANGE_MEMBER_ROLE_REQUEST
>;
