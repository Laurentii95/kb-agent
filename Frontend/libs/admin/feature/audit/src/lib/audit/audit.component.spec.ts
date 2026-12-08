import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  AuditEvent,
  AuditFacade,
  AuditQuery,
  DEFAULT_AUDIT_QUERY,
} from '#kb-agent/admin/data-access/audit';
import { AuditComponent } from './audit.component';

const BY_USER: AuditEvent = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  actorType: 'User',
  actorEmail: 'ada@example.com',
  action: 'CollectionCreated',
  entityType: 'Collection',
  entityId: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  occurredAt: '2026-12-03T10:00:00+00:00',
};

const BY_DELETED_USER: AuditEvent = {
  ...BY_USER,
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5d',
  actorEmail: null,
  action: 'DocumentDeleted',
  entityType: 'Document',
};

const BY_SYSTEM: AuditEvent = {
  ...BY_USER,
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5e',
  actorType: 'System',
  actorEmail: null,
  action: 'PasswordReset',
  entityType: 'User',
};

function fakeFacade(events: AuditEvent[], initial = DEFAULT_AUDIT_QUERY) {
  const query = signal<AuditQuery>(initial);
  return {
    events: signal(events).asReadonly(),
    totalCount: signal(events.length).asReadonly(),
    query: query.asReadonly(),
    loading: signal(false).asReadonly(),
    search: vi.fn((next: AuditQuery) => {
      query.set(next);
      return Promise.resolve();
    }),
  };
}

async function renderPage(events: AuditEvent[], initial = DEFAULT_AUDIT_QUERY) {
  const facade = fakeFacade(events, initial);
  await render(AuditComponent, {
    providers: [
      provideTranslateService(),
      { provide: AuditFacade, useValue: facade },
    ],
  });
  return facade;
}

function rowOf(text: string): HTMLElement {
  const row = screen.getByText(text).closest('tr');
  if (row === null) {
    throw new Error(`No row for ${text}`);
  }
  return row;
}

describe('AuditComponent', () => {
  it('loads the newest events first', async () => {
    const facade = await renderPage([]);

    expect(facade.search).toHaveBeenCalledWith(DEFAULT_AUDIT_QUERY);
  });

  it('shows the action, the actor, the kind of item and the date of every event', async () => {
    await renderPage([BY_USER]);
    const row = rowOf('admin.audit.actionNames.CollectionCreated');

    expect(within(row).getByText('ada@example.com')).toBeTruthy();
    expect(
      within(row).getByText('admin.audit.entityNames.Collection'),
    ).toBeTruthy();
    expect(within(row).getByText('Dec 3, 2026')).toBeTruthy();
  });

  it('names the actors without an address', async () => {
    await renderPage([BY_DELETED_USER, BY_SYSTEM]);

    expect(
      within(rowOf('admin.audit.actionNames.DocumentDeleted')).getByText(
        'admin.audit.actorNames.DeletedUser',
      ),
    ).toBeTruthy();
    expect(
      within(rowOf('admin.audit.actionNames.PasswordReset')).getByText(
        'admin.audit.actorNames.System',
      ),
    ).toBeTruthy();
  });

  it('searches the typed text from the first page', async () => {
    const facade = await renderPage([BY_USER]);

    fireEvent.input(screen.getByLabelText('admin.audit.search'), {
      target: { value: 'ada' },
    });
    fireEvent.submit(screen.getByRole('search'));

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_AUDIT_QUERY,
      search: 'ada',
      offset: 0,
    });
  });

  it('filters the events by action', async () => {
    const facade = await renderPage([BY_USER]);

    fireEvent.click(
      screen.getByRole('combobox', { name: 'admin.audit.fields.action' }),
    );
    fireEvent.click(
      await screen.findByRole('option', {
        name: 'admin.audit.actionNames.DocumentDeleted',
      }),
    );

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_AUDIT_QUERY,
      actions: ['DocumentDeleted'],
      offset: 0,
    });
  });

  it('filters the events by period', async () => {
    const facade = await renderPage([BY_USER]);

    const firstDay = screen.getByPlaceholderText('admin.audit.firstDay');
    fireEvent.input(firstDay, { target: { value: '12/1/2026' } });
    fireEvent.change(firstDay);

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_AUDIT_QUERY,
      firstDay: new Date(2026, 11, 1),
      offset: 0,
    });
  });

  it('sorts the oldest events first', async () => {
    const facade = await renderPage([BY_USER]);

    fireEvent.click(
      screen.getByRole('button', { name: 'admin.audit.fields.occurred' }),
    );

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_AUDIT_QUERY,
      sort: 'OccurredAtAsc',
      offset: 0,
    });
  });

  it('tells that nothing was recorded yet', async () => {
    await renderPage([]);

    expect(screen.getByText('admin.audit.empty')).toBeTruthy();
  });

  it('tells that no event matches the search', async () => {
    await renderPage([], { ...DEFAULT_AUDIT_QUERY, search: 'nobody' });

    expect(screen.getByText('admin.audit.noResults')).toBeTruthy();
  });
});
