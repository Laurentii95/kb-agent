import { SupportedLanguage } from '#kb-agent/shared/util/i18n';
import { Theme } from './theme';

/**
 * The preferences saved for the user who is signed in.
 */
export interface SavedPreferences {
  theme: Theme;
  language: SupportedLanguage;
}

/**
 * Where the preferences of the signed-in user are saved, provided by the application that has a profile.
 */
export abstract class PreferencesStore {
  /**
   * Saves the preferences of the signed-in user.
   *
   * @param preferences The current theme and language.
   * @returns Resolves when the preferences are saved.
   */
  public abstract save(preferences: SavedPreferences): Promise<void>;
}
