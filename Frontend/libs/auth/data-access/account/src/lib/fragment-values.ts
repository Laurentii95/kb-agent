const PAIR_SEPARATOR = '&';
const VALUE_SEPARATOR = '=';

/**
 * Reads the named values an email link carries in its fragment.
 *
 * @param fragment The fragment of the current URL as the router gives it: without `#` and already decoded.
 * @returns The values by name; empty when the fragment is missing.
 */
export function readFragmentValues(
  fragment: string | null,
): Record<string, string> {
  return Object.fromEntries(
    (fragment ?? '').split(PAIR_SEPARATOR).map(splitPair),
  );
}

function splitPair(pair: string): [string, string] {
  const separator = pair.indexOf(VALUE_SEPARATOR);
  return separator < 0
    ? [pair, '']
    : [pair.slice(0, separator), pair.slice(separator + 1)];
}
