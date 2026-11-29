import * as z from 'zod';
import { COLLECTION_RESPONSE } from './collection.schema';

export const CREATE_COLLECTION_REQUEST = z.object({
  name: z.string(),
  description: z.string().nullable(),
});

export type CreateCollectionRequest = z.infer<typeof CREATE_COLLECTION_REQUEST>;

export const CREATE_COLLECTION_RESPONSE = COLLECTION_RESPONSE;

export type CreateCollectionResponse = z.infer<
  typeof CREATE_COLLECTION_RESPONSE
>;
