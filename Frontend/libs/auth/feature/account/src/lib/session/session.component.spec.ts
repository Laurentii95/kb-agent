import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { Session, SessionFacade } from '#kb-agent/auth/data-access/account';
import { SessionComponent } from './session.component';

const SESSION: Session = {
  userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  tenant: {
    id: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e',
    name: 'Rossi Consulting',
    role: 'Owner',
  },
};

async function renderPage() {
  const sessionFacade = {
    session: signal<Session | null>(SESSION).asReadonly(),
  };
  await render(SessionComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
    ],
  });
}

describe('SessionComponent', () => {
  it('shows the workspace, the role and the email address of the user', async () => {
    await renderPage();

    expect(
      screen.getByRole('heading', { name: 'auth.account.session.title' }),
    ).toBeTruthy();
    expect(screen.getByText('Rossi Consulting')).toBeTruthy();
    expect(screen.getByText('auth.account.session.roles.Owner')).toBeTruthy();
    expect(screen.getByText('mario@example.com')).toBeTruthy();
  });
});
