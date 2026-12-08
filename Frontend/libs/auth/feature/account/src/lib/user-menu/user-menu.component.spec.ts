import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Session, SessionFacade } from '#kb-agent/auth/data-access/account';
import { UserMenuComponent } from './user-menu.component';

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

async function renderMenu(logout: () => Promise<void>) {
  const sessionFacade = {
    session: signal<Session | null>(SESSION).asReadonly(),
    logout: vi.fn(logout),
  };
  await render(UserMenuComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
    ],
  });
  const navigateByUrl = vi
    .spyOn(TestBed.inject(Router), 'navigateByUrl')
    .mockResolvedValue(true);
  fireEvent.click(
    screen.getByRole('button', { name: 'auth.account.userMenu.label' }),
  );
  return { sessionFacade, navigateByUrl };
}

describe('UserMenuComponent', () => {
  it('shows the initial and the email address of the user', async () => {
    await renderMenu(() => Promise.resolve());

    expect(screen.getByText('M')).toBeTruthy();
    expect(await screen.findByText('mario@example.com')).toBeTruthy();
  });

  it('links to the profile', async () => {
    await renderMenu(() => Promise.resolve());

    expect(
      (
        await screen.findByRole('menuitem', {
          name: /auth.account.userMenu.profile/,
        })
      ).getAttribute('href'),
    ).toBe('/profile');
  });

  it('signs out and goes to the login page', async () => {
    const { sessionFacade, navigateByUrl } = await renderMenu(() =>
      Promise.resolve(),
    );

    fireEvent.click(
      await screen.findByRole('menuitem', {
        name: /auth.account.userMenu.logout/,
      }),
    );

    await vi.waitFor(() =>
      expect(navigateByUrl).toHaveBeenCalledWith('/login'),
    );
    expect(sessionFacade.logout).toHaveBeenCalledOnce();
  });

  it('stays on the page when signing out fails', async () => {
    const { navigateByUrl } = await renderMenu(() =>
      Promise.reject(new Error('Network down')),
    );

    fireEvent.click(
      await screen.findByRole('menuitem', {
        name: /auth.account.userMenu.logout/,
      }),
    );

    await Promise.resolve();
    expect(navigateByUrl).not.toHaveBeenCalled();
  });
});
