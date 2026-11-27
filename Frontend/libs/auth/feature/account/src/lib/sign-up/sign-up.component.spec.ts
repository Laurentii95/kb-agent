import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { AccountFacade } from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { SignUpComponent } from './sign-up.component';

const SUBMIT = { name: 'auth.account.signUp.submit' };

function type(label: string, value: string): void {
  fireEvent.input(screen.getByLabelText(label), { target: { value } });
}

function fill(email: string, password: string, workspaceName: string): void {
  type('auth.account.fields.email', email);
  type('auth.account.fields.password', password);
  type('auth.account.fields.workspaceName', workspaceName);
}

async function renderPage(signUp: () => Promise<void>) {
  const accountFacade = {
    signUp: vi.fn(signUp),
    resendEmailConfirmation: vi.fn(() => Promise.resolve()),
  };
  await render(SignUpComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: AccountFacade, useValue: accountFacade },
    ],
  });
  return accountFacade;
}

describe('SignUpComponent', () => {
  it('signs up with the trimmed values and asks to check the email', async () => {
    const accountFacade = await renderPage(() => Promise.resolve());

    fill(' mario@example.com ', 'Correct-horse-42', ' Rossi Consulting ');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByRole('heading', {
        name: 'auth.account.signUp.checkEmailTitle',
      }),
    ).toBeTruthy();
    expect(accountFacade.signUp).toHaveBeenCalledWith({
      email: 'mario@example.com',
      password: 'Correct-horse-42',
      workspaceName: 'Rossi Consulting',
    });
  });

  it.each([
    ['not-an-email', 'Correct-horse-42', 'Workspace'],
    ['mario@example.com', 'too-weak', 'Workspace'],
    ['mario@example.com', 'Correct-horse-42', '   '],
  ])(
    'does not sign up when a field breaks its rules (%s, %s, %s)',
    async (email, password, workspaceName) => {
      const accountFacade = await renderPage(() => Promise.resolve());

      fill(email, password, workspaceName);
      fireEvent.click(screen.getByRole('button', SUBMIT));

      await vi.waitFor(() =>
        expect(screen.getByRole('button', SUBMIT)).toBeTruthy(),
      );
      expect(accountFacade.signUp).not.toHaveBeenCalled();
    },
  );

  it('shows the invalid email address next to its field', async () => {
    await renderPage(() => Promise.resolve());

    fill('not-an-email', 'Correct-horse-42', 'Workspace');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText('auth.account.validation.emailInvalid'),
    ).toBeTruthy();
  });

  it('shows the field errors the backend answers with under their fields', async () => {
    await renderPage(() =>
      Promise.reject(
        new ApiProblemError({
          status: 400,
          title: 'The request is not valid.',
          detail: 'One or more fields are not valid.',
          code: 'common.validation_failed',
          errors: { email: ['Enter a valid email address.'] },
        }),
      ),
    );

    fill('mario@example.com', 'Correct-horse-42', 'Workspace');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText('Enter a valid email address.'),
    ).toBeTruthy();
  });

  it('sends the confirmation link again to the address just used', async () => {
    const accountFacade = await renderPage(() => Promise.resolve());
    fill('mario@example.com', 'Correct-horse-42', 'Workspace');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    fireEvent.click(
      await screen.findByRole('button', {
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
