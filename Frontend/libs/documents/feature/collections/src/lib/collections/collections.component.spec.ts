import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  Collection,
  CollectionsFacade,
  CollectionsQuery,
  DEFAULT_COLLECTIONS_QUERY,
} from '#kb-agent/documents/data-access/collections';
import { CollectionsComponent } from './collections.component';

const MANAGED: Collection = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  name: 'Contracts',
  description: 'Signed contracts',
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

const READ_ONLY: Collection = {
  ...MANAGED,
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  name: 'Invoices',
  access: 'Viewer',
};

function fakeFacade(collections: Collection[]) {
  const query = signal<CollectionsQuery>(DEFAULT_COLLECTIONS_QUERY);
  return {
    collections: signal(collections).asReadonly(),
    totalCount: signal(collections.length).asReadonly(),
    query: query.asReadonly(),
    loading: signal(false).asReadonly(),
    search: vi.fn((next: CollectionsQuery) => {
      query.set(next);
      return Promise.resolve();
    }),
    delete: vi.fn(() => Promise.resolve()),
  };
}

async function renderPage(collections: Collection[]) {
  const facade = fakeFacade(collections);
  await render(CollectionsComponent, {
    providers: [
      provideRouter([]),
      provideTranslateService(),
      { provide: CollectionsFacade, useValue: facade },
    ],
  });
  return facade;
}

function rowOf(name: string): HTMLElement {
  const row = screen.getByRole('cell', { name }).closest('tr');
  if (row === null) {
    throw new Error(`No row for ${name}`);
  }
  return row;
}

describe('CollectionsComponent', () => {
  it('loads the first page sorted by name', async () => {
    const facade = await renderPage([]);

    expect(facade.search).toHaveBeenCalledWith(DEFAULT_COLLECTIONS_QUERY);
  });

  it('shows the collections with the access of the user', async () => {
    await renderPage([MANAGED, READ_ONLY]);

    expect(
      within(rowOf('Contracts')).getByText(
        'documents.collections.access.Manager',
      ),
    ).toBeTruthy();
    expect(
      within(rowOf('Invoices')).getByText(
        'documents.collections.access.Viewer',
      ),
    ).toBeTruthy();
  });

  it('shows when every collection was last changed', async () => {
    await renderPage([MANAGED]);

    expect(within(rowOf('Contracts')).getByText('Nov 29, 2026')).toBeTruthy();
  });

  it('links every collection to the page of its documents', async () => {
    await renderPage([MANAGED]);

    expect(
      screen.getByRole('link', { name: 'Contracts' }).getAttribute('href'),
    ).toBe(`/collections/${MANAGED.id}`);
  });

  it('offers edit and delete only on the collections the user manages', async () => {
    await renderPage([MANAGED, READ_ONLY]);

    expect(
      within(rowOf('Contracts')).getByRole('button', {
        name: 'documents.collections.delete.action',
      }),
    ).toBeTruthy();
    expect(within(rowOf('Invoices')).queryAllByRole('button')).toEqual([]);
  });

  it('searches the typed text from the first page', async () => {
    const facade = await renderPage([MANAGED]);

    fireEvent.input(screen.getByLabelText('documents.collections.search'), {
      target: { value: 'contr' },
    });
    fireEvent.submit(screen.getByRole('search'));

    expect(facade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_COLLECTIONS_QUERY,
      search: 'contr',
      offset: 0,
    });
  });

  it('shows the empty state when the user has no collection', async () => {
    await renderPage([]);

    expect(screen.getByText('documents.collections.empty')).toBeTruthy();
  });

  it('deletes a collection once the user confirms', async () => {
    const facade = await renderPage([MANAGED]);

    fireEvent.click(
      within(rowOf('Contracts')).getByRole('button', {
        name: 'documents.collections.delete.action',
      }),
    );
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'documents.collections.delete.confirm',
      }),
    );

    await vi.waitFor(() => expect(facade.delete).toHaveBeenCalledWith(MANAGED));
  });

  it('keeps the collection when the user cancels the deletion', async () => {
    const facade = await renderPage([MANAGED]);

    fireEvent.click(
      within(rowOf('Contracts')).getByRole('button', {
        name: 'documents.collections.delete.action',
      }),
    );
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'documents.collections.dialog.cancel',
      }),
    );

    await vi.waitFor(() =>
      expect(
        screen.queryByRole('button', {
          name: 'documents.collections.delete.confirm',
        }),
      ).toBeNull(),
    );
    expect(facade.delete).not.toHaveBeenCalled();
  });
});
