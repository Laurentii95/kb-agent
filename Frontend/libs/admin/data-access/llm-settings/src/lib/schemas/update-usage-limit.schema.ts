import * as z from 'zod';

export const UPDATE_USAGE_LIMIT_REQUEST = z.object({
  monthlyLimitUsd: z.number().nullable(),
});

export type UpdateUsageLimitRequest = z.infer<
  typeof UPDATE_USAGE_LIMIT_REQUEST
>;
