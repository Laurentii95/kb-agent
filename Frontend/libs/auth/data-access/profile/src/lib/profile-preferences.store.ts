import {
  EnvironmentProviders,
  Injectable,
  makeEnvironmentProviders,
} from '@angular/core';
import { toApiLanguage, toApiTheme } from '#kb-agent/auth/data-access/account';
import {
  PreferencesStore,
  SavedPreferences,
} from '#kb-agent/shared/data-access/preferences';
import { ProfileApiService } from './profile-api.service';

/**
 * Saves the theme and the language of the signed-in user in their profile.
 */
@Injectable({ providedIn: 'root' })
export class ProfilePreferencesStore extends PreferencesStore {
  constructor(private readonly _profileApiService: ProfileApiService) {
    super();
  }

  public save(preferences: SavedPreferences): Promise<void> {
    return this._profileApiService.updateProfile({
      language: toApiLanguage(preferences.language),
      theme: toApiTheme(preferences.theme),
    });
  }
}

/**
 * Provides the profile as the place where the preferences of the signed-in user are saved.
 *
 * @returns The providers to add to the configuration of an application with a profile.
 */
export function provideProfilePreferences(): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: PreferencesStore, useExisting: ProfilePreferencesStore },
  ]);
}
