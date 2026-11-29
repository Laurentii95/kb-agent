import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ProfileFacade } from '#kb-agent/auth/data-access/profile';
import { TwoFactorSetupComponent } from './two-factor-setup.component';

const SETUP = {
  key: 'JBSWY3DPEHPK3PXPJBSW',
  authenticatorUri: 'otpauth://totp/kb-agent:mario%40example.com?secret=JBSW',
};
const RECOVERY_CODES = ['AB12C-DE34F', 'GH56I-JK78L'];
const CODE = 'auth.account.fields.authenticatorCode';
const ENABLE = { name: 'auth.profile.twoFactor.enable' };

async function renderSetup(enableTwoFactor: () => Promise<readonly string[]>) {
  const profileFacade = { enableTwoFactor: vi.fn(enableTwoFactor) };
  const enabled = vi.fn();
  const failed = vi.fn();
  await render(TwoFactorSetupComponent, {
    providers: [
      provideTranslateService(),
      { provide: ProfileFacade, useValue: profileFacade },
    ],
    inputs: { setup: SETUP },
    on: { enabled, failed },
  });
  return { profileFacade, enabled, failed };
}

function typeCode(value: string): void {
  fireEvent.input(screen.getByLabelText(CODE), { target: { value } });
}

describe('TwoFactorSetupComponent', () => {
  it('shows the QR code and the key in groups easy to type', async () => {
    await renderSetup(() => Promise.resolve(RECOVERY_CODES));

    expect(
      screen.getByRole('img', { name: 'auth.profile.twoFactor.qrLabel' }),
    ).toBeTruthy();
    expect(screen.getByText('jbsw y3dp ehpk 3pxp jbsw')).toBeTruthy();
  });

  it('enables two-factor authentication with the trimmed code and passes on the recovery codes', async () => {
    const { profileFacade, enabled } = await renderSetup(() =>
      Promise.resolve(RECOVERY_CODES),
    );

    typeCode(' 123456 ');
    fireEvent.click(screen.getByRole('button', ENABLE));

    await vi.waitFor(() =>
      expect(enabled).toHaveBeenCalledWith(RECOVERY_CODES),
    );
    expect(profileFacade.enableTwoFactor).toHaveBeenCalledWith({
      code: '123456',
    });
  });

  it('tells when the code is refused', async () => {
    const { failed } = await renderSetup(() =>
      Promise.reject(new Error('The code is not valid.')),
    );

    typeCode('000000');
    fireEvent.click(screen.getByRole('button', ENABLE));

    await vi.waitFor(() => expect(failed).toHaveBeenCalledOnce());
  });

  it('shows the missing code without sending it', async () => {
    const { profileFacade } = await renderSetup(() =>
      Promise.resolve(RECOVERY_CODES),
    );

    fireEvent.click(screen.getByRole('button', ENABLE));

    expect(
      await screen.findByText('auth.account.validation.codeRequired'),
    ).toBeTruthy();
    expect(profileFacade.enableTwoFactor).not.toHaveBeenCalled();
  });
});
