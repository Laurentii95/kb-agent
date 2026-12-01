import * as z from 'zod';
import { GRANT_LEVELS } from '#kb-agent/documents/data-access/collections';

export const DOCUMENT_STATUSES = [
  'Pending',
  'Processing',
  'Ready',
  'Failed',
] as const;
export type DocumentStatus = (typeof DOCUMENT_STATUSES)[number];

export const DOCUMENT_FAILURE_REASONS = [
  'FileMissing',
  'Unreadable',
  'NoText',
  'ProcessingFailed',
] as const;
export type DocumentFailureReason = (typeof DOCUMENT_FAILURE_REASONS)[number];

export const DOCUMENT_FORMATS = ['Pdf', 'Docx', 'Text', 'Markdown'] as const;
export type DocumentFormat = (typeof DOCUMENT_FORMATS)[number];

export const DOCUMENT_RESPONSE = z.object({
  id: z.uuid(),
  collectionId: z.uuid(),
  name: z.string(),
  format: z.enum(DOCUMENT_FORMATS),
  sizeBytes: z.int().nonnegative(),
  status: z.enum(DOCUMENT_STATUSES),
  failureReason: z.enum(DOCUMENT_FAILURE_REASONS).nullable(),
  access: z.enum(GRANT_LEVELS),
  createdAt: z.iso.datetime({ offset: true }),
  updatedAt: z.iso.datetime({ offset: true }),
  version: z.int().nonnegative(),
});

export type DocumentResponse = z.infer<typeof DOCUMENT_RESPONSE>;
