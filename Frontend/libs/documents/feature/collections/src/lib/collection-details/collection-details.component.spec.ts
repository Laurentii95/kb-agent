import { signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import {
  DEFAULT_DOCUMENTS_QUERY,
  DocumentsFacade,
} from '#kb-agent/documents/data-access/documents';
import {
  CollectionDetailsComponent,
  OPEN_COLLECTION,
} from './collection-details.component';

const COLLECTION: Collection = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  name: 'Contracts',
  description: 'Signed contracts',
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-30T10:00:00+00:00',
  version: 812,
};

const OPEN = { name: 'documents.collections.details.open' };
const EDIT = { name: 'documents.collections.edit' };
const DELETE = { name: 'documents.collections.delete.action' };
const UPLOAD = { name: 'documents.documents.upload' };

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

async function renderDetails(
  collection: Collection = COLLECTION,
  listed: Collection[] = [collection],
) {
  const sheet = { close: vi.fn() };
  const collectionsFacade = {
    collections: signal(listed).asReadonly(),
    delete: vi.fn(() => Promise.resolve()),
  };
  const documentsFacade = fakeDocumentsFacade();
  await render(CollectionDetailsComponent, {
    providers: [
      provideTranslateService(),
      { provide: MAT_DIALOG_DATA, useValue: collection },
      { provide: MatDialogRef, useValue: sheet },
      { provide: CollectionsFacade, useValue: collectionsFacade },
      { provide: DocumentsFacade, useValue: documentsFacade },
    ],
  });
  return { sheet, collectionsFacade, documentsFacade };
}

describe('CollectionDetailsComponent', () => {
  it('shows the name, the access and the description of the collection', async () => {
    await renderDetails();

    expect(screen.getByRole('heading', { name: 'Contracts' })).toBeTruthy();
    expect(
      screen.getByText('documents.collections.access.Manager'),
    ).toBeTruthy();
    expect(screen.getByText('Signed contracts')).toBeTruthy();
  });

  it('shows the latest version of the collection in the list', async () => {
    await renderDetails(COLLECTION, [{ ...COLLECTION, name: 'Agreements' }]);

    expect(screen.getByRole('heading', { name: 'Agreements' })).toBeTruthy();
  });

  it('lists the documents of the collection', async () => {
    const { documentsFacade } = await renderDetails();

    expect(documentsFacade.open).toHaveBeenCalledWith(COLLECTION.id);
    expect(screen.getByRole('button', UPLOAD)).toBeTruthy();
  });

  it('closes asking to open the page of the collection', async () => {
    const { sheet } = await renderDetails();

    fireEvent.click(screen.getByRole('button', OPEN));

    expect(sheet.close).toHaveBeenCalledWith(OPEN_COLLECTION);
  });

  it('closes once the user confirms the deletion', async () => {
    const { sheet, collectionsFacade } = await renderDetails();

    fireEvent.click(screen.getByRole('button', DELETE));
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'documents.collections.delete.confirm',
      }),
    );

    await vi.waitFor(() => expect(sheet.close).toHaveBeenCalledWith());
    expect(collectionsFacade.delete).toHaveBeenCalledWith(COLLECTION);
  });

  it('offers a viewer neither edit, delete nor upload', async () => {
    await renderDetails({ ...COLLECTION, access: 'Viewer' });

    expect(screen.getByRole('button', OPEN)).toBeTruthy();
    expect(screen.queryByRole('button', EDIT)).toBeNull();
    expect(screen.queryByRole('button', DELETE)).toBeNull();
    expect(screen.queryByRole('button', UPLOAD)).toBeNull();
  });
});
