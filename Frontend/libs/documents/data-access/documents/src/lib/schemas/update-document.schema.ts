import * as z from 'zod';
import { DOCUMENT_RESPONSE } from './document.schema';

export const UPDATE_DOCUMENT_REQUEST = z.object({
  name: z.string(),
  version: z.int().nonnegative(),
});

export type UpdateDocumentRequest = z.infer<typeof UPDATE_DOCUMENT_REQUEST>;

export const UPDATE_DOCUMENT_RESPONSE = DOCUMENT_RESPONSE;

export type UpdateDocumentResponse = z.infer<typeof UPDATE_DOCUMENT_RESPONSE>;
