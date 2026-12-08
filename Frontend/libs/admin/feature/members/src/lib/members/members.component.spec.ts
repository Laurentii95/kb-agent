import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  DEFAULT_MEMBERS_QUERY,
  Member,
  MemberLlmAccessFacade,
  MembersFacade,
  MembersQuery,
} from '#kb-agent/admin/data-access/members';
import { MembersComponent } from './members.component';

const OWNER: Member = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  email: 'ada@example.com',
  role: 'Owner',
  joinedAt: '2026-12-01T10:00:00+00:00',
  canChangeRole: false,
  canRemove: false,
  canTransferOwnership: false,
  canChangeLlmAccess: false,
};

const MEMBER: Member = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  email: 'grace@example.com',
  role: 'Member',
  joinedAt: '2026-12-03T10:00:00+00:00',
  canChangeRole: true,
  canRemove: true,
  canTransferOwnership: true,
  canChangeLlmAccess: true,
};

const CHANGE_ROLE = { name: 'admin.members.changeRole.action' };
const TRANSFER = { name: 'admin.members.transfer.action' };
const REMOVE = { name: 'admin.members.remove.action' };
const LLM_ACCESS = { name: 'admin.members.llmAccess.action' };

function fakeFacade(members: Member[]) {
  const query = signal<MembersQuery>(DEFAULT_MEMBERS_QUERY);
  return {
    members: signal(members).asReadonly(),
    totalCount: signal(members.length).asReadonly(),
    query: query.asReadonly(),
    loading: signal(false).asReadonly(),
    search: vi.fn((next: MembersQuery) => {
      query.set(next);
      return Promise.resolve();
    }),
    changeRole: vi.fn(() => Promise.resolve()),
    remove: vi.fn(() => Promise.resolve()),
    transferOwnership: vi.fn(() => Promise.resolve()),
  };
}

async function renderPage(members: Member[]) {
  const facade = fakeFacade(members);
  await render(MembersComponent, {
    providers: [
      provideTranslateService(),
      { provide: MembersFacade, useValue: facade },
      {
        provide: MemberLlmAccessFacade,
        useValue: {
          access: signal(null).asReadonly(),
          load: vi.fn(() => Promise.resolve()),
          save: vi.fn(() => Promise.resolve()),
        },
      },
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

describe('MembersComponent', () => {
  it('loads the newest members first', async () => {
    const facade = await renderPage([]);

    expect(facade.search).toHaveBeenCalledWith(DEFAULT_MEMBERS_QUERY);
  });

  it('shows the role and the date every member joined', async () => {
    await renderPage([MEMBER]);
    const row = rowOf('grace@example.com');

    expect(within(row).getByText('admin.roles.Member')).toBeTruthy();
    expect(within(row).getByText('Dec 3, 2026')).toBeTruthy();
  });

  it('offers only the actions the user may take on each member', async () => {
    await renderPage([OWNER, MEMBER]);
    const owner = rowOf('ada@example.com');
    const member = rowOf('grace@example.com');

    expect(within(owner).queryByRole('button', CHANGE_ROLE)).toBeNull();
    expect(within(owner).queryByRole('button', TRANSFER)).toBeNull();
    expect(within(owner).queryByRole('button', REMOVE)).toBeNull();
    expect(within(owner).queryByRole('button', LLM_ACCESS)).toBeNull();
    expect(within(member).getByRole('button', CHANGE_ROLE)).toBeTruthy();
    expect(within(member).getByRole('button', TRANSFER)).toBeTruthy();
    expect(within(member).getByRole('button', REMOVE)).toBeTruthy();
    expect(within(member).getByRole('button', LLM_ACCESS)).toBeTruthy();
  });

  it('searches the typed text from the first page', async () => {
    const facade = await renderPage([MEMBER]);

    fireEvent.input(screen.getByLabelText('admin.members.search'), {
      target: { value: 'grace' },
    });
    fireEvent.submit(screen.getByRole('search'));

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_MEMBERS_QUERY,
      search: 'grace',
      offset: 0,
    });
  });

  it('filters the members by role', async () => {
    const facade = await renderPage([MEMBER]);

    fireEvent.click(
      screen.getByRole('combobox', { name: 'admin.members.fields.role' }),
    );
    fireEvent.click(
      await screen.findByRole('option', { name: 'admin.roles.Admin' }),
    );

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_MEMBERS_QUERY,
      roles: ['Admin'],
      offset: 0,
    });
  });

  it('sorts the members by address', async () => {
    const facade = await renderPage([MEMBER]);

    fireEvent.click(
      screen.getByRole('button', { name: 'admin.members.fields.email' }),
    );

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_MEMBERS_QUERY,
      sort: 'EmailAsc',
      offset: 0,
    });
  });

  it('shows the empty state when no member matches the search', async () => {
    await renderPage([]);

    expect(screen.getByText('admin.members.noResults')).toBeTruthy();
  });

  it('opens the dialog that changes the role', async () => {
    await renderPage([MEMBER]);

    fireEvent.click(
      within(rowOf('grace@example.com')).getByRole('button', CHANGE_ROLE),
    );

    expect(
      await screen.findByRole('dialog', {
        name: 'admin.members.changeRole.title',
      }),
    ).toBeTruthy();
  });

  it('opens the dialog that sets the model access', async () => {
    await renderPage([MEMBER]);

    fireEvent.click(
      within(rowOf('grace@example.com')).getByRole('button', LLM_ACCESS),
    );

    expect(
      await screen.findByRole('dialog', {
        name: 'admin.members.llmAccess.title',
      }),
    ).toBeTruthy();
  });

  it('opens the dialog that transfers the ownership', async () => {
    await renderPage([MEMBER]);

    fireEvent.click(
      within(rowOf('grace@example.com')).getByRole('button', TRANSFER),
    );

    expect(
      await screen.findByRole('dialog', {
        name: 'admin.members.transfer.title',
      }),
    ).toBeTruthy();
  });

  it('removes a member once the user confirms', async () => {
    const facade = await renderPage([MEMBER]);

    fireEvent.click(
      within(rowOf('grace@example.com')).getByRole('button', REMOVE),
    );
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'admin.members.remove.confirm',
      }),
    );

    await vi.waitFor(() => expect(facade.remove).toHaveBeenCalledWith(MEMBER));
  });

  it('keeps the member when the user cancels the removal', async () => {
    const facade = await renderPage([MEMBER]);

    fireEvent.click(
      within(rowOf('grace@example.com')).getByRole('button', REMOVE),
    );
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'admin.members.dialog.cancel',
      }),
    );

    await vi.waitFor(() =>
      expect(
        screen.queryByRole('button', { name: 'admin.members.remove.confirm' }),
      ).toBeNull(),
    );
    expect(facade.remove).not.toHaveBeenCalled();
  });
});
