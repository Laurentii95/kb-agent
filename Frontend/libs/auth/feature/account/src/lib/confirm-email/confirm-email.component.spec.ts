import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { AccountFacade } from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { ConfirmEmailComponent } from './confirm-email.component';

const USER_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d';
const VALID_FRAGMENT = `userId=${USER_ID}&token=abc+def/=`;

async function renderPage(
  fragment: string | null,
  confirmEmail: () => Promise<void>,
) {
  const accountFacade = {
    confirmEmail: vi.fn(confirmEmail),
    resendEmailConfirmation: vi.fn(() => Promise.resolve()),
  };
  let navigate = vi.fn();
  await render(ConfirmEmailComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
      { provide: AccountFacade, useValue: accountFacade },
    ],
    configureTestBed: (testBed) => {
      navigate = vi
        .spyOn(testBed.inject(Router), 'navigate')
        .mockResolvedValue(true);
    },
  });
  return { accountFacade, navigate };
}

describe('ConfirmEmailComponent', () => {
  it('confirms the email address with the values of the link and removes them from the address bar', async () => {
    const { accountFacade, navigate } = await renderPage(VALID_FRAGMENT, () =>
      Promise.resolve(),
    );

    expect(
      await screen.findByText('auth.account.confirmEmail.confirmed'),
    ).toBeTruthy();
    expect(accountFacade.confirmEmail).toHaveBeenCalledWith({
      userId: USER_ID,
      token: 'abc+def/=',
    });
    expect(navigate).toHaveBeenCalledWith(
      [],
      expect.objectContaining({ replaceUrl: true }),
    );
  });

  it('offers a new link without calling the backend when the link is malformed', async () => {
    const { accountFacade } = await renderPage('token=abc', () =>
      Promise.resolve(),
    );

    expect(
      await screen.findByText('auth.account.confirmEmail.invalid'),
    ).toBeTruthy();
    expect(accountFacade.confirmEmail).not.toHaveBeenCalled();
  });

  it('offers a new link when the backend refuses the link', async () => {
    await renderPage(VALID_FRAGMENT, () =>
      Promise.reject(
        new ApiProblemError({
          status: 422,
          title: 'Error',
          detail: 'The link has expired.',
          code: 'accounts.confirmation_link_invalid',
        }),
      ),
    );

    expect(
      await screen.findByText('auth.account.confirmEmail.invalid'),
    ).toBeTruthy();
  });

  it('sends a new confirmation link to the address entered', async () => {
    const { accountFacade } = await renderPage(null, () => Promise.resolve());
    fireEvent.input(await screen.findByLabelText('auth.account.fields.email'), {
      target: { value: 'mario@example.com' },
    });

    fireEvent.click(
      screen.getByRole('button', {
        name: 'auth.account.login.resendConfirmation',
      }),
    );

    expect((await screen.findByRole('status')).textContent).toContain(
      'auth.account.login.confirmationResent',
    );
    expect(accountFacade.resendEmailConfirmation).toHaveBeenCalledWith({
      email: 'mario@example.com',
    });
  });
});
