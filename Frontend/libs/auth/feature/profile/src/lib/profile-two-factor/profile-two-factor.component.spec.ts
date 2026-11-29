import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Profile, ProfileFacade } from '#kb-agent/auth/data-access/profile';
import { ProfileTwoFactorComponent } from './profile-two-factor.component';

const PROFILE: Profile = {
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  twoFactorEnabled: false,
  recoveryCodesLeft: 0,
};
const SETUP = { key: 'JBSWY3DP', authenticatorUri: 'otpauth://totp/x' };
const RECOVERY_CODES = ['AB12C-DE34F', 'GH56I-JK78L'];

async function renderCard(profile: Profile) {
  const profileFacade = {
    profile: signal<Profile | null>(profile).asReadonly(),
    load: vi.fn(() => Promise.resolve()),
    setUpTwoFactor: vi.fn(() => Promise.resolve(SETUP)),
    enableTwoFactor: vi.fn(() => Promise.resolve(RECOVERY_CODES)),
    renewRecoveryCodes: vi.fn(() => Promise.resolve(RECOVERY_CODES)),
    disableTwoFactor: vi.fn(() => Promise.resolve()),
  };
  await render(ProfileTwoFactorComponent, {
    providers: [
      provideTranslateService(),
      { provide: ProfileFacade, useValue: profileFacade },
    ],
  });
  return { profileFacade };
}

describe('ProfileTwoFactorComponent', () => {
  it('loads the profile and offers the setup while two-factor authentication is off', async () => {
    const { profileFacade } = await renderCard(PROFILE);

    expect(profileFacade.load).toHaveBeenCalledOnce();
    expect(screen.getByText('auth.profile.twoFactor.disabled')).toBeTruthy();
  });

  it('shows the QR code of a new key, then the recovery codes once enabled', async () => {
    await renderCard(PROFILE);

    fireEvent.click(
      screen.getByRole('button', { name: /auth.profile.twoFactor.setUp/ }),
    );
    expect(
      await screen.findByRole('img', {
        name: 'auth.profile.twoFactor.qrLabel',
      }),
    ).toBeTruthy();
    fireEvent.input(
      screen.getByLabelText('auth.account.fields.authenticatorCode'),
      { target: { value: '123456' } },
    );
    fireEvent.click(
      screen.getByRole('button', { name: 'auth.profile.twoFactor.enable' }),
    );

    expect(await screen.findByText(RECOVERY_CODES[0])).toBeTruthy();
  });

  it('shows the recovery codes left and the changes while two-factor authentication is on', async () => {
    await renderCard({
      ...PROFILE,
      twoFactorEnabled: true,
      recoveryCodesLeft: 7,
    });

    expect(screen.getByText('auth.profile.twoFactor.enabled')).toBeTruthy();
    expect(
      screen.getByRole('button', { name: /auth.profile.twoFactor.disable/ }),
    ).toBeTruthy();
  });
});
