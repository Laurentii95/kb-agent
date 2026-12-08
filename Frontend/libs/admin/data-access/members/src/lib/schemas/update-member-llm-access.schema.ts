import * as z from 'zod';
import {
  LLM_MODEL_CATEGORIES,
  LLM_PROVIDERS,
} from '#kb-agent/admin/data-access/llm-settings';

export const UPDATE_MEMBER_LLM_ACCESS_REQUEST = z.object({
  allModels: z.boolean(),
  providers: z.array(z.enum(LLM_PROVIDERS)),
  categories: z.array(z.enum(LLM_MODEL_CATEGORIES)),
  modelIds: z.array(z.string()),
  monthlyLimitUsd: z.number().nullable(),
});

export type UpdateMemberLlmAccessRequest = z.infer<
  typeof UPDATE_MEMBER_LLM_ACCESS_REQUEST
>;
