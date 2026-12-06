import * as z from 'zod';

export const LLM_PROVIDERS = ['Anthropic', 'OpenAI', 'Gemini'] as const;
export type LlmProvider = (typeof LLM_PROVIDERS)[number];

export const LLM_MODEL_CATEGORIES = ['Fast', 'Balanced', 'Advanced'] as const;
export type LlmModelCategory = (typeof LLM_MODEL_CATEGORIES)[number];

const PROVIDER_KEY = z.object({
  provider: z.enum(LLM_PROVIDERS),
  keySuffix: z.string().nullable(),
  updatedAt: z.iso.datetime({ offset: true }).nullable(),
  paidTierRequired: z.boolean(),
});

const MODEL = z.object({
  id: z.string(),
  provider: z.enum(LLM_PROVIDERS),
  displayName: z.string(),
  category: z.enum(LLM_MODEL_CATEGORIES),
});

export const GET_LLM_SETTINGS_RESPONSE = z.object({
  providerKeys: z.array(PROVIDER_KEY),
  defaultModelId: z.string().nullable(),
  models: z.array(MODEL),
  enabledModelIds: z.array(z.string()),
  canManageKeys: z.boolean(),
});

export type GetLlmSettingsResponse = z.infer<typeof GET_LLM_SETTINGS_RESPONSE>;
