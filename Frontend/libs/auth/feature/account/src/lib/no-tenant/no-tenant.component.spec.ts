import { signal } from '@angular/core';
import { Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  SessionFacade,
  UserTenant,
  UserTenantsFacade,
} from '#kb-agent/auth/data-access/account';
import { NoTenantComponent } from './no-tenant.component';

const JOINED: UserTenant = {
  tenantId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3f',
  name: 'Bianchi Studio',
  role: 'Member',
};

async function renderPage(joined: UserTenant[]) {
  const tenants = signal<readonly UserTenant[]>([]);
  const userTenantsFacade = {
    tenants: tenants.asReadonly(),
    load: vi.fn(() => {
      tenants.set(joined);
      return Promise.resolve();
    }),
  };
  const sessionFacade = {
    switchTenant: vi.fn(() => Promise.resolve()),
    createTenant: vi.fn(() => Promise.resolve()),
    logout: vi.fn(() => Promise.resolve()),
  };
  const router = { navigateByUrl: vi.fn(() => Promise.resolve(true)) };
  await render(NoTenantComponent, {
    providers: [
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
      { provide: UserTenantsFacade, useValue: userTenantsFacade },
      { provide: Router, useValue: router },
    ],
  });
  return { sessionFacade, router };
}

describe('NoTenantComponent', () => {
  it('offers to create a workspace when the user belongs to none', async () => {
    const { sessionFacade } = await renderPage([]);

    expect(
      screen.getByRole('heading', { name: 'auth.account.noTenant.title' }),
    ).toBeTruthy();
    expect(
      screen.getByRole('button', { name: 'auth.account.createTenant.submit' }),
    ).toBeTruthy();
    expect(sessionFacade.switchTenant).not.toHaveBeenCalled();
  });

  it('opens the home page once a workspace is created', async () => {
    const { router } = await renderPage([]);

    fireEvent.input(
      screen.getByLabelText('auth.account.fields.workspaceName'),
      { target: { value: 'Bianchi Studio' } },
    );
    fireEvent.click(
      screen.getByRole('button', { name: 'auth.account.createTenant.submit' }),
    );

    await vi.waitFor(() =>
      expect(router.navigateByUrl).toHaveBeenCalledWith('/'),
    );
  });

  it('switches to a workspace joined in the meantime and opens the home page', async () => {
    const { sessionFacade, router } = await renderPage([JOINED]);

    await vi.waitFor(() =>
      expect(router.navigateByUrl).toHaveBeenCalledWith('/'),
    );
    expect(sessionFacade.switchTenant).toHaveBeenCalledWith(JOINED.tenantId);
  });

  it('signs out and goes to the login page', async () => {
    const { sessionFacade, router } = await renderPage([]);

    fireEvent.click(
      screen.getByRole('button', { name: /auth.account.userMenu.logout/ }),
    );

    await vi.waitFor(() =>
      expect(router.navigateByUrl).toHaveBeenCalledWith('/login'),
    );
    expect(sessionFacade.logout).toHaveBeenCalledOnce();
  });
});
