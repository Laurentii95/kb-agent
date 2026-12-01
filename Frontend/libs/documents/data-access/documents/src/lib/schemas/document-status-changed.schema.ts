import * as z from 'zod';
import { DOCUMENT_FAILURE_REASONS, DOCUMENT_STATUSES } from './document.schema';

export const DOCUMENT_STATUS_CHANGED_MESSAGE = z.object({
  documentId: z.uuid(),
  collectionId: z.uuid(),
  status: z.enum(DOCUMENT_STATUSES),
  failureReason: z.enum(DOCUMENT_FAILURE_REASONS).nullable(),
  version: z.int().nonnegative(),
});

export type DocumentStatusChangedMessage = z.infer<
  typeof DOCUMENT_STATUS_CHANGED_MESSAGE
>;
