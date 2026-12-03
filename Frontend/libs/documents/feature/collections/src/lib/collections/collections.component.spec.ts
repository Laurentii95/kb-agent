import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  Collection,
  CollectionsFacade,
  CollectionsQuery,
  DEFAULT_COLLECTIONS_QUERY,
} from '#kb-agent/documents/data-access/collections';
import {
  DEFAULT_DOCUMENTS_QUERY,
  DocumentsFacade,
} from '#kb-agent/documents/data-access/documents';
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

const UNLISTED: Collection = {
  ...MANAGED,
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5d',
  name: 'Policies',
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
    read: vi.fn((id: string) => Promise.resolve({ ...UNLISTED, id })),
    delete: vi.fn(() => Promise.resolve()),
  };
}

function fakeDocumentsFacade() {
  return {
    documents: signal([]).asReadonly(),
    totalCount: signal(0).asReadonly(),
    query: signal(DEFAULT_DOCUMENTS_QUERY).asReadonly(),
    loading: signal(false).asReadonly(),
    uploading: signal(false).asReadonly(),
    open: vi.fn(() => Promise.resolve()),
    close: vi.fn(() => Promise.resolve()),
    search: vi.fn(() => Promise.resolve()),
  };
}

async function renderPage(collections: Collection[]) {
  const facade = fakeFacade(collections);
  await render(CollectionsComponent, {
    providers: [
      provideRouter([{ path: 'collections/:collectionId', children: [] }]),
      provideTranslateService(),
      { provide: CollectionsFacade, useValue: facade },
      { provide: DocumentsFacade, useValue: fakeDocumentsFacade() },
    ],
  });
  return facade;
}

function currentUrl(): string {
  return TestBed.inject(Router).url;
}

async function openDetailsOf(name: string): Promise<HTMLElement> {
  fireEvent.click(
    within(rowOf(name)).getByRole('button', {
      name: 'documents.collections.details.show',
    }),
  );
  return screen.findByRole('dialog', { name });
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
    expect(
      within(rowOf('Invoices')).queryByRole('button', {
        name: 'documents.collections.delete.action',
      }),
    ).toBeNull();
    expect(
      within(rowOf('Invoices')).queryByRole('button', {
        name: 'documents.collections.edit',
      }),
    ).toBeNull();
  });

  it('shows the details of a collection when the user clicks its row', async () => {
    await renderPage([MANAGED]);

    fireEvent.click(screen.getByRole('cell', { name: 'Signed contracts' }));

    expect(
      await screen.findByRole('dialog', { name: 'Contracts' }),
    ).toBeTruthy();
    expect(currentUrl()).toBe(`/?collection=${MANAGED.id}`);
  });

  it('shows the details of a collection from its details button', async () => {
    await renderPage([MANAGED, READ_ONLY]);

    expect(await openDetailsOf('Invoices')).toBeTruthy();
  });

  it('opens the page of the collection, not its details, when the user clicks its name', async () => {
    await renderPage([MANAGED]);

    fireEvent.click(screen.getByRole('link', { name: 'Contracts' }));

    await vi.waitFor(() =>
      expect(currentUrl()).toBe(`/collections/${MANAGED.id}`),
    );
    expect(screen.queryByRole('dialog')).toBeNull();
  });

  it('shows the details of the collection named in the address', async () => {
    const facade = await renderPage([MANAGED]);

    await TestBed.inject(Router).navigateByUrl(`/?collection=${UNLISTED.id}`);

    expect(
      await screen.findByRole('dialog', { name: 'Policies' }),
    ).toBeTruthy();
    expect(facade.read).toHaveBeenCalledWith(UNLISTED.id);
  });

  it('ignores an address naming no valid collection', async () => {
    const facade = await renderPage([MANAGED]);

    await TestBed.inject(Router).navigateByUrl('/?collection=unknown');

    expect(screen.queryByRole('dialog')).toBeNull();
    expect(facade.read).not.toHaveBeenCalled();
  });

  it('opens the page of the collection from its details', async () => {
    await renderPage([MANAGED]);
    const details = await openDetailsOf('Contracts');

    fireEvent.click(
      within(details).getByRole('button', {
        name: 'documents.collections.details.open',
      }),
    );

    await vi.waitFor(() =>
      expect(currentUrl()).toBe(`/collections/${MANAGED.id}`),
    );
  });

  it('removes the collection from the address when its details close', async () => {
    await renderPage([MANAGED]);
    const details = await openDetailsOf('Contracts');

    fireEvent.click(
      within(details).getByRole('button', { name: 'shared.shell.close' }),
    );

    await vi.waitFor(() => expect(currentUrl()).toBe('/'));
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
