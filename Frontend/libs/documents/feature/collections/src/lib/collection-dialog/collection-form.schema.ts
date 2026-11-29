import * as z from 'zod';

const NAME_MAX_LENGTH = 200;
const DESCRIPTION_MAX_LENGTH = 2000;

export const COLLECTION_FORM = z.object({
  name: z
    .string()
    .trim()
    .min(1, 'documents.collections.validation.nameRequired')
    .max(NAME_MAX_LENGTH, 'documents.collections.validation.nameTooLong'),
  description: z
    .string()
    .trim()
    .max(
      DESCRIPTION_MAX_LENGTH,
      'documents.collections.validation.descriptionTooLong',
    ),
});

export type CollectionForm = z.infer<typeof COLLECTION_FORM>;
