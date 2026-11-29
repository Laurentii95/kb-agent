import * as z from 'zod';
import { DOCUMENT_RESPONSE } from './document.schema';

export const GET_DOCUMENT_RESPONSE = DOCUMENT_RESPONSE;

export type GetDocumentResponse = z.infer<typeof GET_DOCUMENT_RESPONSE>;
