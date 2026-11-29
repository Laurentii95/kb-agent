import * as z from 'zod';
import { DOCUMENT_RESPONSE } from './document.schema';

export const UPLOAD_DOCUMENT_RESPONSE = DOCUMENT_RESPONSE;

export type UploadDocumentResponse = z.infer<typeof UPLOAD_DOCUMENT_RESPONSE>;
