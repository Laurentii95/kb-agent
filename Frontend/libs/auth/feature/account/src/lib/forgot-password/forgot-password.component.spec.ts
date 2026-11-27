import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { AccountFacade } from '#kb-agent/auth/data-access/account';
import { ForgotPasswordComponent } from './forgot-password.component';

const SUBMIT = { name: 'auth.account.forgotPassword.submit' };

async function renderPage() {
  const accountFacade = {
    requestPasswordReset: vi.fn(() => Promise.resolve()),
  };
  await render(ForgotPasswordComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: AccountFacade, useValue: accountFacade },
    ],
  });
  return accountFacade;
}

function typeEmail(value: string): void {
  fireEvent.input(screen.getByLabelText('auth.account.fields.email'), {
    target: { value },
  });
}

describe('ForgotPasswordComponent', () => {
  it('asks for the reset link with the trimmed email address', async () => {
    const accountFacade = await renderPage();

    typeEmail(' mario@example.com ');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect((await screen.findByRole('status')).textContent).toContain(
      'auth.account.forgotPassword.sent',
    );
    expect(accountFacade.requestPasswordReset).toHaveBeenCalledWith({
      email: 'mario@example.com',
    });
  });

  it('shows an invalid email address without asking for the link', async () => {
    const accountFacade = await renderPage();

    typeEmail('not-an-email');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText('auth.account.validation.emailInvalid'),
    ).toBeTruthy();
    expect(accountFacade.requestPasswordReset).not.toHaveBeenCalled();
  });
});
