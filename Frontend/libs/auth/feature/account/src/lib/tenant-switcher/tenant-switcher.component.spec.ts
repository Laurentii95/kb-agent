import { Location } from '@angular/common';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  Session,
  SessionFacade,
  UserTenant,
  UserTenantsFacade,
} from '#kb-agent/auth/data-access/account';
import { OPEN_PAGE } from './open-page';
import { TenantSwitcherComponent } from './tenant-switcher.component';

const TENANT_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e';

const SESSION: Session = {
  userId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d',
  email: 'mario@example.com',
  language: 'It',
  theme: 'System',
  tenant: {
    id: TENANT_ID,
    name: 'Rossi Consulting',
    role: 'Owner',
  },
};

const OTHER_TENANT: UserTenant = {
  tenantId: '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3f',
  name: 'Bianchi Studio',
  role: 'Member',
};

const TENANTS: UserTenant[] = [
  OTHER_TENANT,
  { tenantId: TENANT_ID, name: 'Rossi Consulting', role: 'Owner' },
];

const APP_HOME = '/admin/';

async function renderSwitcher(
  switchTenant: () => Promise<void>,
  canCreateTenant = false,
) {
  const tenants = signal<readonly UserTenant[]>([]);
  const userTenantsFacade = {
    tenants: tenants.asReadonly(),
    load: vi.fn(() => {
      tenants.set(TENANTS);
      return Promise.resolve();
    }),
  };
  const sessionFacade = {
    session: signal<Session | null>(SESSION).asReadonly(),
    switchTenant: vi.fn(switchTenant),
  };
  const assign = vi.fn<(url: string) => void>();
  await render(TenantSwitcherComponent, {
    inputs: { canCreateTenant },
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
      { provide: UserTenantsFacade, useValue: userTenantsFacade },
      { provide: OPEN_PAGE, useValue: assign },
    ],
  });
  const prepareExternalUrl = vi
    .spyOn(TestBed.inject(Location), 'prepareExternalUrl')
    .mockReturnValue(APP_HOME);
  fireEvent.click(
    screen.getByRole('button', { name: 'auth.account.tenantSwitcher.label' }),
  );
  return { sessionFacade, userTenantsFacade, prepareExternalUrl, assign };
}

describe('TenantSwitcherComponent', () => {
  it('shows the current workspace', async () => {
    await renderSwitcher(() => Promise.resolve());

    expect(screen.getAllByText('Rossi Consulting').length).toBeGreaterThan(0);
  });

  it('loads the workspaces of the user when the menu opens, the current one disabled', async () => {
    const { userTenantsFacade } = await renderSwitcher(() => Promise.resolve());

    const current = await screen.findByRole('menuitem', {
      name: /Rossi Consulting/,
    });

    expect(userTenantsFacade.load).toHaveBeenCalledOnce();
    expect(current.hasAttribute('disabled')).toBe(true);
    expect(
      screen.getByRole('menuitem', { name: /Bianchi Studio/ }),
    ).toBeTruthy();
  });

  it('switches to another workspace and opens the app again on its home page', async () => {
    const { sessionFacade, prepareExternalUrl, assign } = await renderSwitcher(
      () => Promise.resolve(),
    );

    fireEvent.click(
      await screen.findByRole('menuitem', { name: /Bianchi Studio/ }),
    );

    await vi.waitFor(() => expect(assign).toHaveBeenCalledWith(APP_HOME));
    expect(sessionFacade.switchTenant).toHaveBeenCalledWith(
      OTHER_TENANT.tenantId,
    );
    expect(prepareExternalUrl).toHaveBeenCalledWith('/');
  });

  it('stays on the page when switching fails', async () => {
    const { sessionFacade, assign } = await renderSwitcher(() =>
      Promise.reject(new Error('Network down')),
    );

    fireEvent.click(
      await screen.findByRole('menuitem', { name: /Bianchi Studio/ }),
    );

    await vi.waitFor(() =>
      expect(sessionFacade.switchTenant).toHaveBeenCalledOnce(),
    );
    expect(assign).not.toHaveBeenCalled();
  });

  it('opens the page that creates a workspace when the app creates workspaces', async () => {
    await renderSwitcher(() => Promise.resolve(), true);

    expect(
      (
        await screen.findByRole('menuitem', {
          name: /auth.account.createTenant.title/,
        })
      ).getAttribute('href'),
    ).toBe('/workspaces/new');
  });

  it('does not offer to create a workspace in the other apps', async () => {
    await renderSwitcher(() => Promise.resolve());

    await screen.findByRole('menuitem', { name: /Bianchi Studio/ });

    expect(
      screen.queryByRole('menuitem', {
        name: /auth.account.createTenant.title/,
      }),
    ).toBeNull();
  });
});
