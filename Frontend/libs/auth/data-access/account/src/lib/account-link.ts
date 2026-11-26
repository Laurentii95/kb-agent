import * as z from 'zod';

const ACCOUNT_LINK = z.object({
  userId: z.uuid(),
  token: z.string().min(1),
});

/**
 * The values of an account email link: the account and its one-time token.
 */
export type AccountLink = z.infer<typeof ACCOUNT_LINK>;

const PAIR_SEPARATOR = '&';
const VALUE_SEPARATOR = '=';

/**
 * Reads the values an account email link carries in its fragment.
 *
 * @param fragment The fragment of the current URL as the router gives it: without `#` and already decoded.
 * @returns The values of the link, or `null` when the fragment is missing or malformed.
 */
export function readAccountLink(fragment: string | null): AccountLink | null {
  const values = Object.fromEntries(
    (fragment ?? '').split(PAIR_SEPARATOR).map(splitPair),
  );
  const link = ACCOUNT_LINK.safeParse(values);
  return link.success ? link.data : null;
}

function splitPair(pair: string): [string, string] {
  const separator = pair.indexOf(VALUE_SEPARATOR);
  return separator < 0
    ? [pair, '']
    : [pair.slice(0, separator), pair.slice(separator + 1)];
}
