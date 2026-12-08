import * as z from 'zod';
import {
  LLM_MODEL_CATEGORIES,
  LLM_PROVIDERS,
  USAGE_LIMIT_AMOUNT,
} from '#kb-agent/admin/data-access/llm-settings';

export const MEMBER_LLM_ACCESS_FORM = z.object({
  allModels: z.boolean(),
  providers: z.array(
    z.object({ provider: z.enum(LLM_PROVIDERS), selected: z.boolean() }),
  ),
  categories: z.array(
    z.object({ category: z.enum(LLM_MODEL_CATEGORIES), selected: z.boolean() }),
  ),
  models: z.array(z.object({ id: z.string(), selected: z.boolean() })),
  monthlyLimitUsd: USAGE_LIMIT_AMOUNT,
});

export type MemberLlmAccessForm = z.infer<typeof MEMBER_LLM_ACCESS_FORM>;
