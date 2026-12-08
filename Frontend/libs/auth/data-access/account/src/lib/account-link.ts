import * as z from 'zod';
import { readFragmentValues } from './fragment-values';

const ACCOUNT_LINK = z.object({
  userId: z.uuid(),
  token: z.string().min(1),
});

/**
 * The values of an account email link: the account and its one-time token.
 */
export type AccountLink = z.infer<typeof ACCOUNT_LINK>;

/**
 * Reads the values an account email link carries in its fragment.
 *
 * @param fragment The fragment of the current URL as the router gives it: without `#` and already decoded.
 * @returns The values of the link, or `null` when the fragment is missing or malformed.
 */
export function readAccountLink(fragment: string | null): AccountLink | null {
  const link = ACCOUNT_LINK.safeParse(readFragmentValues(fragment));
  return link.success ? link.data : null;
}
