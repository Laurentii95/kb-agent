import * as z from 'zod';
import { pagedResponse } from '#kb-agent/shared/data-access/http';
import { COLLECTION_RESPONSE } from './collection.schema';

export const COLLECTION_SORTS = [
  'NameAsc',
  'NameDesc',
  'CreatedAtDesc',
  'CreatedAtAsc',
] as const;
export type CollectionSort = (typeof COLLECTION_SORTS)[number];

export const SEARCH_COLLECTIONS_REQUEST = z.object({
  search: z.string().nullable(),
});

export type SearchCollectionsRequest = z.infer<
  typeof SEARCH_COLLECTIONS_REQUEST
>;

export const SEARCH_COLLECTIONS_RESPONSE = pagedResponse(COLLECTION_RESPONSE);

export type SearchCollectionsResponse = z.infer<
  typeof SEARCH_COLLECTIONS_RESPONSE
>;
