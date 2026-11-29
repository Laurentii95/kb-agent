import { TestBed } from '@angular/core/testing';
import { ProfileApiService } from './profile-api.service';
import { ProfileFacade } from './profile.facade';
import { GetProfileResponse } from './schemas/get-profile.schema';

const PROFILE: GetProfileResponse = {
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  twoFactorEnabled: false,
  recoveryCodesLeft: 0,
};

const RECOVERY_CODES = ['AB12C-DE34F', 'GH56I-JK78L'];

type ProfileApi = Pick<
  ProfileApiService,
  | 'getProfile'
  | 'setUpTwoFactor'
  | 'enableTwoFactor'
  | 'disableTwoFactor'
  | 'renewRecoveryCodes'
>;

function fakeApi(profiles: GetProfileResponse[]): ProfileApi {
  return {
    getProfile: vi.fn(() => Promise.resolve(profiles.shift() ?? PROFILE)),
    setUpTwoFactor: vi.fn(() =>
      Promise.resolve({ key: 'ABCDEFGH', authenticatorUri: 'otpauth://x' }),
    ),
    enableTwoFactor: vi.fn(() =>
      Promise.resolve({ recoveryCodes: RECOVERY_CODES }),
    ),
    disableTwoFactor: vi.fn(() => Promise.resolve()),
    renewRecoveryCodes: vi.fn(() =>
      Promise.resolve({ recoveryCodes: RECOVERY_CODES }),
    ),
  };
}

function createFacade(profileApiService: ProfileApi): ProfileFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: ProfileApiService, useValue: profileApiService }],
  });
  return TestBed.inject(ProfileFacade);
}

describe('ProfileFacade', () => {
  it('has no profile before loading', () => {
    expect(createFacade(fakeApi([])).profile()).toBeNull();
  });

  it('loads the profile', async () => {
    const facade = createFacade(fakeApi([PROFILE]));

    await facade.load();

    expect(facade.profile()).toEqual(PROFILE);
  });

  it('returns the recovery codes and the enabled state once two-factor authentication is enabled', async () => {
    const enabled = {
      ...PROFILE,
      twoFactorEnabled: true,
      recoveryCodesLeft: 2,
    };
    const facade = createFacade(fakeApi([enabled]));

    const recoveryCodes = await facade.enableTwoFactor({ code: '123456' });

    expect(recoveryCodes).toEqual(RECOVERY_CODES);
    expect(facade.profile()).toEqual(enabled);
  });

  it('reloads the profile once two-factor authentication is disabled', async () => {
    const api = fakeApi([PROFILE]);
    const facade = createFacade(api);

    await facade.disableTwoFactor({ password: 'Correct-horse-42' });

    expect(api.disableTwoFactor).toHaveBeenCalledWith({
      password: 'Correct-horse-42',
    });
    expect(facade.profile()).toEqual(PROFILE);
  });

  it('returns the renewed recovery codes and reloads the profile', async () => {
    const api = fakeApi([PROFILE]);
    const facade = createFacade(api);

    const recoveryCodes = await facade.renewRecoveryCodes({
      password: 'Correct-horse-42',
    });

    expect(recoveryCodes).toEqual(RECOVERY_CODES);
    expect(api.getProfile).toHaveBeenCalled();
  });
});
