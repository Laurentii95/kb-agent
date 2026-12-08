import * as z from 'zod';

const USAGE_LIMIT_MAX_USD = 1_000_000;

const AMOUNT = /^(\d{1,7}([.,]\d{1,2})?)?$/;

const NO_LIMIT = '';

const INVALID = 'admin.llmSettings.validation.usageLimitInvalid';

/**
 * Converts the text of the limit field into an amount.
 *
 * @param value The text the user entered, with a dot or a comma as decimal separator.
 * @returns The amount in US dollars, or `null` when the field is empty.
 */
export function toUsageLimit(value: string): number | null {
  const trimmed = value.trim();
  return trimmed === NO_LIMIT ? null : Number(trimmed.replace(',', '.'));
}

export const USAGE_LIMIT_FORM = z.object({
  monthlyLimitUsd: z
    .string()
    .trim()
    .regex(AMOUNT, INVALID)
    .refine((value) => (toUsageLimit(value) ?? 0) <= USAGE_LIMIT_MAX_USD, {
      message: INVALID,
    }),
});

export type UsageLimitForm = z.infer<typeof USAGE_LIMIT_FORM>;
