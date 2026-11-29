import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { ProfileFacade } from '#kb-agent/auth/data-access/profile';
import { TwoFactorManageComponent } from './two-factor-manage.component';

const RECOVERY_CODES = ['AB12C-DE34F', 'GH56I-JK78L'];
const PASSWORD = 'auth.account.fields.password';
const RENEW = { name: /auth.profile.twoFactor.renew/ };
const DISABLE = { name: /auth.profile.twoFactor.disable/ };

async function renderManage(refused = false) {
  const outcome = <T>(value: T): Promise<T> =>
    refused
      ? Promise.reject(new Error('Wrong password'))
      : Promise.resolve(value);
  const profileFacade = {
    renewRecoveryCodes: vi.fn(() => outcome(RECOVERY_CODES)),
    disableTwoFactor: vi.fn(() => outcome(undefined)),
  };
  const renewed = vi.fn();
  const failed = vi.fn();
  await render(TwoFactorManageComponent, {
    providers: [
      provideTranslateService(),
      { provide: ProfileFacade, useValue: profileFacade },
    ],
    on: { renewed, failed },
  });
  return { profileFacade, renewed, failed };
}

function typePassword(value: string): void {
  fireEvent.input(screen.getByLabelText(PASSWORD), { target: { value } });
}

describe('TwoFactorManageComponent', () => {
  it('renews the recovery codes with the current password and passes them on', async () => {
    const { profileFacade, renewed } = await renderManage();

    typePassword('Correct-horse-42');
    fireEvent.click(screen.getByRole('button', RENEW));

    await vi.waitFor(() =>
      expect(renewed).toHaveBeenCalledWith(RECOVERY_CODES),
    );
    expect(profileFacade.renewRecoveryCodes).toHaveBeenCalledWith({
      password: 'Correct-horse-42',
    });
  });

  it('disables two-factor authentication with the current password', async () => {
    const { profileFacade } = await renderManage();

    typePassword('Correct-horse-42');
    fireEvent.click(screen.getByRole('button', DISABLE));

    await vi.waitFor(() =>
      expect(profileFacade.disableTwoFactor).toHaveBeenCalledWith({
        password: 'Correct-horse-42',
      }),
    );
  });

  it('tells when the password is refused', async () => {
    const { failed } = await renderManage(true);

    typePassword('Wrong-horse-42');
    fireEvent.click(screen.getByRole('button', DISABLE));

    await vi.waitFor(() => expect(failed).toHaveBeenCalledOnce());
  });

  it('asks for the password before any change', async () => {
    const { profileFacade } = await renderManage();

    fireEvent.click(screen.getByRole('button', RENEW));

    expect(
      await screen.findByText('auth.account.validation.passwordRequired'),
    ).toBeTruthy();
    expect(profileFacade.renewRecoveryCodes).not.toHaveBeenCalled();
  });
});
