import * as z from 'zod';

export const SET_LLM_PROVIDER_KEY_REQUEST = z.object({
  apiKey: z.string(),
  paidTierConfirmed: z.boolean(),
});

export type SetLlmProviderKeyRequest = z.infer<
  typeof SET_LLM_PROVIDER_KEY_REQUEST
>;
