import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';

export const CONVERSATION_SORTS = ['UpdatedAtDesc', 'UpdatedAtAsc'] as const;
export type ConversationSort = (typeof CONVERSATION_SORTS)[number];

export const SEARCH_CONVERSATIONS_REQUEST = z.object({
  search: z.string().nullable(),
});

export type SearchConversationsRequest = z.infer<
  typeof SEARCH_CONVERSATIONS_REQUEST
>;

export const SEARCH_CONVERSATIONS_RESPONSE = pagedResponse(
  z.object({
    id: z.uuid(),
    title: z.string(),
    createdAt: z.iso.datetime({ offset: true }),
    updatedAt: z.iso.datetime({ offset: true }),
  }),
);

export type SearchConversationsResponse = z.infer<
  typeof SEARCH_CONVERSATIONS_RESPONSE
>;
