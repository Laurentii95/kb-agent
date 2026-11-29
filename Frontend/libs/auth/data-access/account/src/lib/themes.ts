import { Theme } from '#kb-agent/shared/data-access/preferences';

export const ACCOUNT_THEMES = ['System', 'Light', 'Dark'] as const;
export type AccountTheme = (typeof ACCOUNT_THEMES)[number];

const API_THEMES = {
  system: 'System',
  light: 'Light',
  dark: 'Dark',
} as const satisfies Record<Theme, AccountTheme>;

const UI_THEMES = {
  System: 'system',
  Light: 'light',
  Dark: 'dark',
} as const satisfies Record<AccountTheme, Theme>;

/**
 * Converts the theme of the UI into the theme of an account.
 *
 * @param theme The theme chosen in the UI.
 * @returns The matching account theme.
 */
export function toApiTheme(theme: Theme): AccountTheme {
  return API_THEMES[theme];
}

/**
 * Converts the theme of an account into the theme of the UI.
 *
 * @param theme The theme of the account.
 * @returns The matching UI theme.
 */
export function toUiTheme(theme: AccountTheme): Theme {
  return UI_THEMES[theme];
}
