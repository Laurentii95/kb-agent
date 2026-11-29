import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  AccountFacade,
  ClientApp,
  provideClientApp,
  SessionFacade,
} from '#kb-agent/auth/data-access/account';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { LoginComponent } from './login.component';

const EMAIL = 'auth.account.fields.email';
const PASSWORD = 'auth.account.fields.password';
const SUBMIT = { name: 'auth.account.login.submit' };

function problem(code: string, detail: string): ApiProblemError {
  return new ApiProblemError({ status: 422, title: 'Error', detail, code });
}

function type(label: string, value: string): void {
  fireEvent.input(screen.getByLabelText(label), { target: { value } });
}

async function renderPage(
  login: () => Promise<boolean | void>,
  { app = 'Admin', url = '/' }: { app?: ClientApp; url?: string } = {},
) {
  const sessionFacade = { login: vi.fn(login) };
  const accountFacade = {
    resendEmailConfirmation: vi.fn(() => Promise.resolve()),
  };
  await render(LoginComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
      { provide: AccountFacade, useValue: accountFacade },
      provideClientApp(app),
    ],
  });
  await TestBed.inject(Router).navigateByUrl(url);
  const navigateByUrl = vi
    .spyOn(TestBed.inject(Router), 'navigateByUrl')
    .mockResolvedValue(true);
  return { sessionFacade, accountFacade, navigateByUrl };
}

describe('LoginComponent', () => {
  it('offers sign-up in the admin app', async () => {
    await renderPage(() => Promise.resolve());

    expect(
      screen.getByRole('link', { name: 'auth.account.login.signUp' }),
    ).toBeTruthy();
  });

  it('never offers sign-up in the web app', async () => {
    await renderPage(() => Promise.resolve(), { app: 'Web' });

    expect(
      screen.queryByRole('link', { name: 'auth.account.login.signUp' }),
    ).toBeNull();
  });

  it('returns to the requested page after signing in', async () => {
    const { navigateByUrl } = await renderPage(() => Promise.resolve(), {
      url: '/?returnUrl=%2Fcollections',
    });

    type(EMAIL, 'mario@example.com');
    type(PASSWORD, 'Correct-horse-42');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() =>
      expect(navigateByUrl).toHaveBeenCalledWith('/collections'),
    );
  });

  it('keeps the requested page on the way to the second factor', async () => {
    const { navigateByUrl } = await renderPage(() => Promise.resolve(true), {
      url: '/?returnUrl=%2Fcollections',
    });

    type(EMAIL, 'mario@example.com');
    type(PASSWORD, 'Correct-horse-42');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() =>
      expect(navigateByUrl).toHaveBeenCalledWith(
        '/two-factor?returnUrl=%2Fcollections',
      ),
    );
  });

  it('goes to the two-factor page when the account asks for the second factor', async () => {
    const { navigateByUrl } = await renderPage(() => Promise.resolve(true));

    type(EMAIL, 'mario@example.com');
    type(PASSWORD, 'Correct-horse-42');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() =>
      expect(navigateByUrl).toHaveBeenCalledWith('/two-factor'),
    );
  });

  it('signs in with the trimmed email and goes to the home page', async () => {
    const { sessionFacade, navigateByUrl } = await renderPage(() =>
      Promise.resolve(),
    );

    type(EMAIL, '  mario@example.com ');
    type(PASSWORD, 'Correct-horse-42');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() => expect(navigateByUrl).toHaveBeenCalledWith('/'));
    expect(sessionFacade.login).toHaveBeenCalledWith({
      email: 'mario@example.com',
      password: 'Correct-horse-42',
    });
  });

  it('shows the missing fields without signing in', async () => {
    const { sessionFacade } = await renderPage(() => Promise.resolve());

    fireEvent.click(screen.getByRole('button', SUBMIT));

    expect(
      await screen.findByText('auth.account.validation.emailRequired'),
    ).toBeTruthy();
    expect(
      screen.getByText('auth.account.validation.passwordRequired'),
    ).toBeTruthy();
    expect(sessionFacade.login).not.toHaveBeenCalled();
  });

  it('stays on the page when the credentials are refused', async () => {
    const { navigateByUrl } = await renderPage(() =>
      Promise.reject(
        problem('accounts.invalid_credentials', 'Wrong email or password.'),
      ),
    );

    type(EMAIL, 'mario@example.com');
    type(PASSWORD, 'Wrong-password-1');
    fireEvent.click(screen.getByRole('button', SUBMIT));

    await vi.waitFor(() =>
      expect(screen.getByRole('button', SUBMIT).hasAttribute('disabled')).toBe(
        false,
      ),
    );
    expect(navigateByUrl).not.toHaveBeenCalled();
    expect(
      screen.queryByRole('button', {
        name: 'auth.account.login.resendConfirmation',
      }),
    ).toBeNull();
  });

  it('offers to send the confirmation link again when the email is not confirmed', async () => {
    const { accountFacade } = await renderPage(() =>
      Promise.reject(
        problem('accounts.email_not_confirmed', 'Confirm your email first.'),
      ),
    );
    type(EMAIL, 'mario@example.com');
    type(PASSWORD, 'Correct-horse-42');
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
