import { Location } from '@angular/common';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { OPEN_PAGE } from '../tenant-switcher/open-page';
import { CreateTenantComponent } from './create-tenant.component';

const APP_HOME = '/admin/';

async function renderPage(createTenant: () => Promise<void>) {
  const sessionFacade = { createTenant: vi.fn(createTenant) };
  const assign = vi.fn<(url: string) => void>();
  await render(CreateTenantComponent, {
    providers: [
      provideTranslateService(),
      { provide: SessionFacade, useValue: sessionFacade },
      { provide: OPEN_PAGE, useValue: assign },
    ],
  });
  const prepareExternalUrl = vi
    .spyOn(TestBed.inject(Location), 'prepareExternalUrl')
    .mockReturnValue(APP_HOME);
  fireEvent.input(screen.getByLabelText('auth.account.fields.workspaceName'), {
    target: { value: 'Bianchi Studio' },
  });
  fireEvent.click(
    screen.getByRole('button', { name: 'auth.account.createTenant.submit' }),
  );
  return { sessionFacade, assign, prepareExternalUrl };
}

describe('CreateTenantComponent', () => {
  it('creates the workspace and opens the app again on its home page', async () => {
    const { sessionFacade, assign, prepareExternalUrl } = await renderPage(() =>
      Promise.resolve(),
    );

    await vi.waitFor(() => expect(assign).toHaveBeenCalledWith(APP_HOME));
    expect(sessionFacade.createTenant).toHaveBeenCalledWith({
      name: 'Bianchi Studio',
    });
    expect(prepareExternalUrl).toHaveBeenCalledWith('/');
  });

  it('stays on the page when the creation is refused', async () => {
    const { sessionFacade, assign } = await renderPage(() =>
      Promise.reject(new Error('Conflict')),
    );

    await vi.waitFor(() =>
      expect(sessionFacade.createTenant).toHaveBeenCalledOnce(),
    );
    expect(assign).not.toHaveBeenCalled();
  });
});
