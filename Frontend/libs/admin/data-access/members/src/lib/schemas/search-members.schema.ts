import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';
import { MEMBER_RESPONSE, TENANT_ROLES } from './member.schema';

export const MEMBER_SORTS = [
  'JoinedAtDesc',
  'JoinedAtAsc',
  'EmailAsc',
  'EmailDesc',
] as const;
export type MemberSort = (typeof MEMBER_SORTS)[number];

export const SEARCH_MEMBERS_REQUEST = z.object({
  role: z.array(z.enum(TENANT_ROLES)).nullable(),
  search: z.string().nullable(),
});

export type SearchMembersRequest = z.infer<typeof SEARCH_MEMBERS_REQUEST>;

export const SEARCH_MEMBERS_RESPONSE = pagedResponse(MEMBER_RESPONSE);

export type SearchMembersResponse = z.infer<typeof SEARCH_MEMBERS_RESPONSE>;
