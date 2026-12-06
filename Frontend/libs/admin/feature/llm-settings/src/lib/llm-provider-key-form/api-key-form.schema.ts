import * as z from 'zod';

const API_KEY_MAX_LENGTH = 500;

export const API_KEY_FORM = z
  .object({
    apiKey: z
      .string()
      .trim()
      .min(1, 'admin.llmSettings.validation.apiKeyRequired')
      .max(API_KEY_MAX_LENGTH, 'admin.llmSettings.validation.apiKeyTooLong'),
    paidTierRequired: z.boolean(),
    paidTierConfirmed: z.boolean(),
  })
  .refine((form) => !form.paidTierRequired || form.paidTierConfirmed, {
    message: 'admin.llmSettings.validation.paidTierRequired',
    path: ['paidTierConfirmed'],
  });

export type ApiKeyForm = z.infer<typeof API_KEY_FORM>;
