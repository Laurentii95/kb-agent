import * as z from 'zod';
import {
  LLM_MODEL_CATEGORIES,
  LLM_PROVIDERS,
} from '#kb-agent/admin/data-access/llm-settings';

const MODEL = z.object({
  id: z.string(),
  provider: z.enum(LLM_PROVIDERS),
  displayName: z.string(),
  category: z.enum(LLM_MODEL_CATEGORIES),
});

export const GET_MEMBER_LLM_ACCESS_RESPONSE = z.object({
  membershipId: z.uuid(),
  allModels: z.boolean(),
  providers: z.array(z.enum(LLM_PROVIDERS)),
  categories: z.array(z.enum(LLM_MODEL_CATEGORIES)),
  modelIds: z.array(z.string()),
  monthlyLimitUsd: z.number().nullable(),
  month: z.iso.date(),
  spentUsd: z.number(),
  models: z.array(MODEL),
});

export type GetMemberLlmAccessResponse = z.infer<
  typeof GET_MEMBER_LLM_ACCESS_RESPONSE
>;
