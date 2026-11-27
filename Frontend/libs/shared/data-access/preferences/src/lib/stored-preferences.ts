import { SUPPORTED_LANGUAGES } from '#kb-agent/shared/util/i18n';
import * as z from 'zod';
import { THEMES } from './theme';

const STORAGE_KEY = 'kb-agent.preferences';

const STORED_PREFERENCES = z.object({
  theme: z.enum(THEMES).optional(),
  language: z.enum(SUPPORTED_LANGUAGES).optional(),
  sidebarCollapsed: z.boolean().optional(),
});

/**
 * The preferences kept in the browser: theme and language until they are saved in the user's profile, and the
 * state of the sidebar.
 */
export type StoredPreferences = z.infer<typeof STORED_PREFERENCES>;

/**
 * Reads the preferences kept in the browser.
 *
 * @param storage The browser storage, when available.
 * @returns The stored preferences; none when the storage is missing, unreadable or holds something else.
 */
export function readPreferences(
  storage: Storage | undefined,
): StoredPreferences {
  try {
    const stored = STORED_PREFERENCES.safeParse(
      JSON.parse(storage?.getItem(STORAGE_KEY) ?? '{}'),
    );
    return stored.success ? stored.data : {};
  } catch {
    return {};
  }
}

/**
 * Keeps a change of the preferences in the browser, merged with those already stored; when the storage is not
 * writable, the change lasts only until the page is reloaded.
 *
 * @param storage The browser storage, when available.
 * @param change The preferences that changed.
 */
export function storePreferences(
  storage: Storage | undefined,
  change: StoredPreferences,
): void {
  try {
    storage?.setItem(
      STORAGE_KEY,
      JSON.stringify({ ...readPreferences(storage), ...change }),
    );
  } catch {
    return;
  }
}
