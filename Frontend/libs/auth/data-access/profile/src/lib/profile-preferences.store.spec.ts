import { TestBed } from '@angular/core/testing';
import { PreferencesStore } from '#kb-agent/shared/data-access/preferences';
import { ProfileApiService } from './profile-api.service';
import { provideProfilePreferences } from './profile-preferences.store';

describe('ProfilePreferencesStore', () => {
  it('saves the preferences in the profile, in the values of the API', async () => {
    const api = { updateProfile: vi.fn(() => Promise.resolve()) };
    TestBed.configureTestingModule({
      providers: [
        provideProfilePreferences(),
        { provide: ProfileApiService, useValue: api },
      ],
    });

    await TestBed.inject(PreferencesStore).save({
      theme: 'dark',
      language: 'it',
    });

    expect(api.updateProfile).toHaveBeenCalledWith({
      language: 'It',
      theme: 'Dark',
    });
  });
});
