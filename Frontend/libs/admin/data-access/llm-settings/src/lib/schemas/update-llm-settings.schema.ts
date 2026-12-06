import * as z from 'zod';

export const UPDATE_LLM_SETTINGS_REQUEST = z.object({
  enabledModelIds: z.array(z.string()),
  defaultModelId: z.string().nullable(),
});

export type UpdateLlmSettingsRequest = z.infer<
  typeof UPDATE_LLM_SETTINGS_REQUEST
>;
