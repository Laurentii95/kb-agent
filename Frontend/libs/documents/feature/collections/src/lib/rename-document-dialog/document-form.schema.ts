import * as z from 'zod';

const NAME_MAX_LENGTH = 255;

export const DOCUMENT_FORM = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'documents.documents.validation.nameRequired')
    .max(NAME_MAX_LENGTH, 'documents.documents.validation.nameTooLong'),
});

export type DocumentForm = z.infer<typeof DOCUMENT_FORM>;
