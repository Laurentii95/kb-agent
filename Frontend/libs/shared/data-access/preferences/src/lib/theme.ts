/**
 * The color themes the user can choose; `system` follows the operating system.
 */
export const THEMES = ['light', 'dark', 'system'] as const;

/**
 * A color theme the user can choose.
 */
export type Theme = (typeof THEMES)[number];
