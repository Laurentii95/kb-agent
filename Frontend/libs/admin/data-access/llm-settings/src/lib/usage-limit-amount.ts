import * as z from 'zod';

const USAGE_LIMIT_MAX_USD = 1_000_000;

const AMOUNT = /^(\d{1,7}([.,]\d{1,2})?)?$/;

const NO_LIMIT = '';

const INVALID = 'admin.llmSettings.validation.usageLimitInvalid';

/**
 * Converts the text of a usage limit field into an amount.
 *
 * @param value The text the user entered, with a dot or a comma as decimal separator.
 * @returns The amount in US dollars, or `null` when the field is empty.
 */
export function toUsageLimit(value: string): number | null {
  const trimmed = value.trim();
  return trimmed === NO_LIMIT ? null : Number(trimmed.replace(',', '.'));
}

/**
 * Converts a monthly usage limit into the text of its field.
 *
 * @param limit The limit in US dollars, or `null` for no limit.
 * @returns The text of the field, empty for no limit.
 */
export function usageLimitText(limit: number | null): string {
  return limit === null ? NO_LIMIT : String(limit);
}

/**
 * The text of a monthly usage limit field: empty for no limit, or an amount between zero and the largest limit, with
 * at most two decimals.
 */
export const USAGE_LIMIT_AMOUNT = z
  .string()
  .trim()
  .regex(AMOUNT, INVALID)
  .refine((value) => (toUsageLimit(value) ?? 0) <= USAGE_LIMIT_MAX_USD, {
    message: INVALID,
  });
