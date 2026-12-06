import * as z from 'zod';

/**
 * The value of the default model field when no model is chosen.
 */
export const NO_MODEL = '';

export const LLM_MODELS_FORM = z
  .object({
    models: z.array(z.object({ id: z.string(), enabled: z.boolean() })),
    defaultModelId: z.string(),
  })
  .refine(
    (form) =>
      form.defaultModelId !== NO_MODEL ||
      !form.models.some((model) => model.enabled),
    {
      message: 'admin.llmSettings.validation.defaultModelRequired',
      path: ['defaultModelId'],
    },
  )
  .refine(
    (form) =>
      form.defaultModelId === NO_MODEL ||
      form.models.some(
        (model) => model.enabled && model.id === form.defaultModelId,
      ),
    {
      message: 'admin.llmSettings.validation.defaultModelNotEnabled',
      path: ['defaultModelId'],
    },
  );

export type LlmModelsForm = z.infer<typeof LLM_MODELS_FORM>;
