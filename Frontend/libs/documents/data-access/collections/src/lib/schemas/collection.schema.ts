import * as z from 'zod';

export const GRANT_LEVELS = ['Viewer', 'Contributor', 'Manager'] as const;
export type GrantLevel = (typeof GRANT_LEVELS)[number];

export const COLLECTION_RESPONSE = z.object({
  id: z.uuid(),
  name: z.string(),
  description: z.string().nullable(),
  access: z.enum(GRANT_LEVELS),
  createdAt: z.iso.datetime({ offset: true }),
  updatedAt: z.iso.datetime({ offset: true }),
  version: z.int().nonnegative(),
});

export type CollectionResponse = z.infer<typeof COLLECTION_RESPONSE>;
