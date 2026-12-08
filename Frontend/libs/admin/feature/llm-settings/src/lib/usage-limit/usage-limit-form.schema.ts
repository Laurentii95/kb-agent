import * as z from 'zod';
import { USAGE_LIMIT_AMOUNT } from '#kb-agent/admin/data-access/llm-settings';

export const USAGE_LIMIT_FORM = z.object({
  monthlyLimitUsd: USAGE_LIMIT_AMOUNT,
});

export type UsageLimitForm = z.infer<typeof USAGE_LIMIT_FORM>;
