import * as z from 'zod';
import {
  CHAT_MODEL_CATEGORIES,
  CHAT_MODEL_PROVIDERS,
} from '#kb-agent/chat/data-access/chat';
import { pagedResponse } from '#kb-agent/shared/data-access/http';

export const LLM_MODEL_SORTS = ['CategoryAsc', 'DisplayNameAsc'] as const;
export type LlmModelSort = (typeof LLM_MODEL_SORTS)[number];

export const SEARCH_LLM_MODELS_RESPONSE = pagedResponse(
  z.object({
    id: z.string(),
    provider: z.enum(CHAT_MODEL_PROVIDERS),
    displayName: z.string(),
    category: z.enum(CHAT_MODEL_CATEGORIES),
    isDefault: z.boolean(),
  }),
);

export type SearchLlmModelsResponse = z.infer<
  typeof SEARCH_LLM_MODELS_RESPONSE
>;
