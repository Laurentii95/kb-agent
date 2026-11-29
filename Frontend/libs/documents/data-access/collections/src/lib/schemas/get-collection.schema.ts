import * as z from 'zod';
import { COLLECTION_RESPONSE } from './collection.schema';

export const GET_COLLECTION_RESPONSE = COLLECTION_RESPONSE;

export type GetCollectionResponse = z.infer<typeof GET_COLLECTION_RESPONSE>;
