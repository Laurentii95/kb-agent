import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { TwoFactorComponent } from './two-factor.component';

const AUTHENTICATOR_CODE = 'auth.account.fields.authenticatorCode';
const RECOVERY_CODE = 'auth.account.fields.recoveryCode';
const SUBMIT = { name: 'auth.account.twoFactor.submit' };
const USE_RECOVERY_CODE = { name: /auth.account.twoFactor.useRecoveryCode/ };

function type(label: string, value: string): void {
  fireEvent.input(screen.getByLabelText(label), { target: { value } });
}

async function renderPage(verify: () => Promise<void>, url = '/') {
  const sessionFacade = {
    loginWithAuthenticatorCode: vi.fn(verify),
    loginWithRecoveryCode: vi.fn(verify),
  };
  await render(TwoFactorComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
    ],
  });
  await TestBed.inject(Router).navigateByUrl(url);
  const navigateByUrl = vi
    .spyOn(TestBed.inject(Router), 'navigateByUrl')
    .mockResolvedValue(true);
  return { sessionFacade, navigateByUrl };
}

describe('TwoFactorComponent', () => {
  it('returns to the requested page after the second factor', async () => {
    const { navigateByUrl } = await renderPage(
      () => Promise.resolve(),
      '/?returnUrl=%2Fcollections',
    );

    type(AUTHENTICATOR_CODE, '123456');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() =>
      expect(navigateByUrl).toHaveBeenCalledWith('/collections'),
    );
  });

  it('signs in with the trimmed code of the authenticator app and goes to the home page', async () => {
    const { sessionFacade, navigateByUrl } = await renderPage(() =>
      Promise.resolve(),
    );

    type(AUTHENTICATOR_CODE, ' 123456 ');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() => expect(navigateByUrl).toHaveBeenCalledWith('/'));
    expect(sessionFacade.loginWithAuthenticatorCode).toHaveBeenCalledWith({
      code: '123456',
    });
  });

  it('signs in with a recovery code once the user switches to it', async () => {
    const { sessionFacade, navigateByUrl } = await renderPage(() =>
      Promise.resolve(),
    );

    fireEvent.click(screen.getByRole('button', USE_RECOVERY_CODE));
    type(RECOVERY_CODE, 'AB12C-DE34F');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() => expect(navigateByUrl).toHaveBeenCalledWith('/'));
    expect(sessionFacade.loginWithRecoveryCode).toHaveBeenCalledWith({
      recoveryCode: 'AB12C-DE34F',
    });
  });

  it('shows the missing code without sending it', async () => {
    const { sessionFacade } = await renderPage(() => Promise.resolve());

    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText('auth.account.validation.codeRequired'),
    ).toBeTruthy();
    expect(sessionFacade.loginWithAuthenticatorCode).not.toHaveBeenCalled();
  });

  it('stays on the page when the code is refused', async () => {
    const { sessionFacade, navigateByUrl } = await renderPage(() =>
      Promise.reject(
        new ApiProblemError({
          status: 422,
          title: 'Error',
          detail: 'The code is not valid.',
          code: 'accounts.two_factor_code_invalid',
        }),
      ),
    );

    type(AUTHENTICATOR_CODE, '000000');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() =>
      expect(sessionFacade.loginWithAuthenticatorCode).toHaveBeenCalled(),
    );
    expect(navigateByUrl).not.toHaveBeenCalled();
  });
});
