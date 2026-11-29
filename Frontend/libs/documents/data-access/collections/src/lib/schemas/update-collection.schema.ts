import * as z from 'zod';
import { COLLECTION_RESPONSE } from './collection.schema';

export const UPDATE_COLLECTION_REQUEST = z.object({
  name: z.string(),
  description: z.string().nullable(),
  version: z.int().nonnegative(),
});

export type UpdateCollectionRequest = z.infer<typeof UPDATE_COLLECTION_REQUEST>;

export const UPDATE_COLLECTION_RESPONSE = COLLECTION_RESPONSE;

export type UpdateCollectionResponse = z.infer<
  typeof UPDATE_COLLECTION_RESPONSE
>;
