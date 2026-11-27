import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { AccountFacade } from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { ResetPasswordComponent } from './reset-password.component';

const USER_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d';
const VALID_FRAGMENT = `userId=${USER_ID}&token=reset-token`;
const NEW_PASSWORD = 'Brand-new-password-9';
const SUBMIT = { name: 'auth.account.resetPassword.submit' };

async function renderPage(
  fragment: string | null,
  resetPassword: () => Promise<void>,
) {
  const accountFacade = { resetPassword: vi.fn(resetPassword) };
  await render(ResetPasswordComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
      { provide: AccountFacade, useValue: accountFacade },
    ],
    configureTestBed: (testBed) => {
      vi.spyOn(testBed.inject(Router), 'navigate').mockResolvedValue(true);
    },
  });
  return accountFacade;
}

function choose(password: string, repeated: string): void {
  fireEvent.input(screen.getByLabelText('auth.account.fields.newPassword'), {
    target: { value: password },
  });
  fireEvent.input(
    screen.getByLabelText('auth.account.fields.confirmPassword'),
    { target: { value: repeated } },
  );
  fireEvent.click(screen.getByRole('button', SUBMIT));
}

describe('ResetPasswordComponent', () => {
  it('sets the new password with the values of the link', async () => {
    const accountFacade = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(),
    );

    choose(NEW_PASSWORD, NEW_PASSWORD);

    expect((await screen.findByRole('status')).textContent).toContain(
      'auth.account.resetPassword.done',
    );
    expect(accountFacade.resetPassword).toHaveBeenCalledWith({
      userId: USER_ID,
      token: 'reset-token',
      newPassword: NEW_PASSWORD,
    });
  });

  it('shows that the passwords differ without sending them', async () => {
    const accountFacade = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(),
    );

    choose(NEW_PASSWORD, 'Another-password-9');

    expect(
      await screen.findByText('auth.account.validation.passwordsDiffer'),
    ).toBeTruthy();
    expect(accountFacade.resetPassword).not.toHaveBeenCalled();
  });

  it('offers a new link when the backend refuses the link', async () => {
    await renderPage(VALID_FRAGMENT, () =>
      Promise.reject(
        new ApiProblemError({
          status: 422,
          title: 'Error',
          detail: 'The link has expired.',
          code: 'accounts.reset_link_invalid',
        }),
      ),
    );

    choose(NEW_PASSWORD, NEW_PASSWORD);

    expect(
      await screen.findByRole('link', {
        name: 'auth.account.resetPassword.requestNew',
      }),
    ).toBeTruthy();
  });

  it('offers a new link at once when the link is missing', async () => {
    await renderPage(null, () => Promise.resolve());

    expect(
      await screen.findByText('auth.account.resetPassword.invalid'),
    ).toBeTruthy();
    expect(screen.queryByRole('button', SUBMIT)).toBeNull();
  });
});
