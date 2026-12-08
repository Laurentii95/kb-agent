import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';
import { INVITATION_RESPONSE, INVITATION_STATUSES } from './invitation.schema';

export const INVITATION_SORTS = [
  'CreatedAtDesc',
  'CreatedAtAsc',
  'EmailAsc',
  'EmailDesc',
] as const;
export type InvitationSort = (typeof INVITATION_SORTS)[number];

export const SEARCH_INVITATIONS_REQUEST = z.object({
  status: z.array(z.enum(INVITATION_STATUSES)).nullable(),
  search: z.string().nullable(),
});

export type SearchInvitationsRequest = z.infer<
  typeof SEARCH_INVITATIONS_REQUEST
>;

export const SEARCH_INVITATIONS_RESPONSE = pagedResponse(INVITATION_RESPONSE);

export type SearchInvitationsResponse = z.infer<
  typeof SEARCH_INVITATIONS_RESPONSE
>;
