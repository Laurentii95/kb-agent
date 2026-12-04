/**
 * The route segments of the LLM settings pages.
 */
export const LLM_SETTINGS_SEGMENTS = {
  llmSettings: 'llm-settings',
} as const;

/**
 * The absolute paths of the LLM settings pages, for links and redirects.
 */
export const LLM_SETTINGS_PATHS = {
  llmSettings: `/${LLM_SETTINGS_SEGMENTS.llmSettings}`,
} as const;
