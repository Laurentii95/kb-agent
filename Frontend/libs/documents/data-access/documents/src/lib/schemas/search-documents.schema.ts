import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';
import { DOCUMENT_RESPONSE, DOCUMENT_STATUSES } from './document.schema';

export const DOCUMENT_SORTS = [
  'CreatedAtDesc',
  'CreatedAtAsc',
  'NameAsc',
  'NameDesc',
] as const;
export type DocumentSort = (typeof DOCUMENT_SORTS)[number];

export const SEARCH_DOCUMENTS_REQUEST = z.object({
  collectionId: z.uuid(),
  status: z.array(z.enum(DOCUMENT_STATUSES)).nullable(),
  search: z.string().nullable(),
});

export type SearchDocumentsRequest = z.infer<typeof SEARCH_DOCUMENTS_REQUEST>;

export const SEARCH_DOCUMENTS_RESPONSE = pagedResponse(DOCUMENT_RESPONSE);

export type SearchDocumentsResponse = z.infer<typeof SEARCH_DOCUMENTS_RESPONSE>;
