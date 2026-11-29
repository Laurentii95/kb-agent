import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { AccountFacade } from './account.facade';
import { AccountApiService } from './account-api.service';
import { provideClientApp } from './client-app';

const NEW_ACCOUNT = {
  email: 'mario@example.com',
  password: 'Correct-horse-42',
  workspaceName: 'Rossi Consulting',
};

function createFacade(): {
  facade: AccountFacade;
  api: Pick<
    AccountApiService,
    | 'signUp'
    | 'resetPassword'
    | 'requestPasswordReset'
    | 'resendEmailConfirmation'
  >;
} {
  const api = {
    signUp: vi.fn(() => Promise.resolve()),
    resetPassword: vi.fn(() => Promise.resolve()),
    requestPasswordReset: vi.fn(() => Promise.resolve()),
    resendEmailConfirmation: vi.fn(() => Promise.resolve()),
  };
  TestBed.configureTestingModule({
    providers: [
      provideTranslateService(),
      provideClientApp('Web'),
      { provide: AccountApiService, useValue: api },
    ],
  });
  return { facade: TestBed.inject(AccountFacade), api };
}

describe('AccountFacade', () => {
  it('signs up in the current language of the UI', async () => {
    const { facade, api } = createFacade();
    await firstValueFrom(TestBed.inject(TranslateService).use('es'));

    await facade.signUp(NEW_ACCOUNT);

    expect(api.signUp).toHaveBeenCalledWith({ ...NEW_ACCOUNT, language: 'Es' });
  });

  it('signs up in English before a language is chosen', async () => {
    const { facade, api } = createFacade();

    await facade.signUp(NEW_ACCOUNT);

    expect(api.signUp).toHaveBeenCalledWith({ ...NEW_ACCOUNT, language: 'En' });
  });

  it('sends the values of the reset link with the new password', async () => {
    const { facade, api } = createFacade();
    const request = {
      userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
      token: 'token',
      newPassword: 'Brand-new-password-9',
    };

    await facade.resetPassword(request);

    expect(api.resetPassword).toHaveBeenCalledWith(request);
  });

  it('asks for a reset link leading to the running app', async () => {
    const { facade, api } = createFacade();

    await facade.requestPasswordReset({ email: 'mario@example.com' });

    expect(api.requestPasswordReset).toHaveBeenCalledWith({
      email: 'mario@example.com',
      app: 'Web',
    });
  });

  it('asks for the confirmation link again leading to the running app', async () => {
    const { facade, api } = createFacade();

    await facade.resendEmailConfirmation({ email: 'mario@example.com' });

    expect(api.resendEmailConfirmation).toHaveBeenCalledWith({
      email: 'mario@example.com',
      app: 'Web',
    });
  });
});
