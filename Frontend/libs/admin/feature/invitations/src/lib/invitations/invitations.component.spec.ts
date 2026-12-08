import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  DEFAULT_INVITATIONS_QUERY,
  Invitation,
  InvitationsFacade,
  InvitationsQuery,
} from '#kb-agent/admin/data-access/invitations';
import { InvitationsComponent } from './invitations.component';

const PENDING: Invitation = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  email: 'ada@example.com',
  role: 'Member',
  status: 'Pending',
  createdAt: '2026-12-01T10:00:00+00:00',
  expiresAt: '2026-12-08T10:00:00+00:00',
};

const ACCEPTED: Invitation = {
  ...PENDING,
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  email: 'grace@example.com',
  role: 'Admin',
  status: 'Accepted',
};

const REVOKE = { name: 'admin.invitations.revoke.action' };

function fakeFacade(invitations: Invitation[]) {
  const query = signal<InvitationsQuery>(DEFAULT_INVITATIONS_QUERY);
  return {
    invitations: signal(invitations).asReadonly(),
    totalCount: signal(invitations.length).asReadonly(),
    query: query.asReadonly(),
    loading: signal(false).asReadonly(),
    search: vi.fn((next: InvitationsQuery) => {
      query.set(next);
      return Promise.resolve();
    }),
    invite: vi.fn(() => Promise.resolve(PENDING)),
    revoke: vi.fn(() => Promise.resolve()),
  };
}

async function renderPage(invitations: Invitation[]) {
  const facade = fakeFacade(invitations);
  await render(InvitationsComponent, {
    providers: [
      provideTranslateService(),
      { provide: InvitationsFacade, useValue: facade },
    ],
  });
  return facade;
}

function rowOf(email: string): HTMLElement {
  const row = screen.getByText(email).closest('tr');
  if (row === null) {
    throw new Error(`No row for ${email}`);
  }
  return row;
}

describe('InvitationsComponent', () => {
  it('loads the newest invitations first', async () => {
    const facade = await renderPage([]);

    expect(facade.search).toHaveBeenCalledWith(DEFAULT_INVITATIONS_QUERY);
  });

  it('shows the role, the state and the dates of every invitation', async () => {
    await renderPage([PENDING]);
    const row = rowOf('ada@example.com');

    expect(
      within(row).getByText('admin.invitations.roles.Member'),
    ).toBeTruthy();
    expect(
      within(row).getByText('admin.invitations.statuses.Pending'),
    ).toBeTruthy();
    expect(within(row).getByText('Dec 1, 2026')).toBeTruthy();
    expect(within(row).getByText('Dec 8, 2026')).toBeTruthy();
  });

  it('offers the revocation only of pending invitations', async () => {
    await renderPage([PENDING, ACCEPTED]);

    expect(
      within(rowOf('ada@example.com')).getByRole('button', REVOKE),
    ).toBeTruthy();
    expect(
      within(rowOf('grace@example.com')).queryByRole('button', REVOKE),
    ).toBeNull();
  });

  it('searches the typed text from the first page', async () => {
    const facade = await renderPage([PENDING]);

    fireEvent.input(screen.getByLabelText('admin.invitations.search'), {
      target: { value: 'ada' },
    });
    fireEvent.submit(screen.getByRole('search'));

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_INVITATIONS_QUERY,
      search: 'ada',
      offset: 0,
    });
  });

  it('filters the invitations by state', async () => {
    const facade = await renderPage([PENDING]);

    fireEvent.click(
      screen.getByRole('combobox', { name: 'admin.invitations.fields.status' }),
    );
    fireEvent.click(
      await screen.findByRole('option', {
        name: 'admin.invitations.statuses.Expired',
      }),
    );

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_INVITATIONS_QUERY,
      statuses: ['Expired'],
      offset: 0,
    });
  });

  it('sorts the invitations by address', async () => {
    const facade = await renderPage([PENDING]);

    fireEvent.click(
      screen.getByRole('button', { name: 'admin.invitations.fields.email' }),
    );

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_INVITATIONS_QUERY,
      sort: 'EmailAsc',
      offset: 0,
    });
  });

  it('shows the empty state when nobody was invited', async () => {
    await renderPage([]);

    expect(screen.getByText('admin.invitations.empty')).toBeTruthy();
  });

  it('opens the invitation dialog', async () => {
    await renderPage([]);

    fireEvent.click(
      screen.getByRole('button', { name: /admin\.invitations\.invite/ }),
    );

    expect(
      await screen.findByRole('dialog', {
        name: 'admin.invitations.dialog.title',
      }),
    ).toBeTruthy();
  });

  it('revokes an invitation once the user confirms', async () => {
    const facade = await renderPage([PENDING]);

    fireEvent.click(
      within(rowOf('ada@example.com')).getByRole('button', REVOKE),
    );
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'admin.invitations.revoke.confirm',
      }),
    );

    await vi.waitFor(() => expect(facade.revoke).toHaveBeenCalledWith(PENDING));
  });

  it('keeps the invitation when the user cancels the revocation', async () => {
    const facade = await renderPage([PENDING]);

    fireEvent.click(
      within(rowOf('ada@example.com')).getByRole('button', REVOKE),
    );
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'admin.invitations.dialog.cancel',
      }),
    );

    await vi.waitFor(() =>
      expect(
        screen.queryByRole('button', {
          name: 'admin.invitations.revoke.confirm',
        }),
      ).toBeNull(),
    );
    expect(facade.revoke).not.toHaveBeenCalled();
  });
});
