import * as z from 'zod';

export const GET_USAGE_LIMIT_RESPONSE = z.object({
  monthlyLimitUsd: z.number().nullable(),
  month: z.iso.date(),
  spentUsd: z.number(),
});

export type GetUsageLimitResponse = z.infer<typeof GET_USAGE_LIMIT_RESPONSE>;
