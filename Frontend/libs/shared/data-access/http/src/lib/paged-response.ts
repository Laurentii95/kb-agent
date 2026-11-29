import * as z from 'zod';

/**
 * Builds the schema of one page of the results of a backend search.
 *
 * @param itemSchema The schema of one result.
 * @returns The schema of the page: its results, the total number of results, the offset and the limit.
 */
export function pagedResponse<T extends z.ZodType>(itemSchema: T) {
  return z.object({
    items: z.array(itemSchema),
    totalCount: z.int(),
    offset: z.int(),
    limit: z.int(),
  });
}
