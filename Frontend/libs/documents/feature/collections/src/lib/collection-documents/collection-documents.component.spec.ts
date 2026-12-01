import { signal } from '@angular/core';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import {
  CollectionDocument,
  DEFAULT_DOCUMENTS_QUERY,
  DocumentsFacade,
  DocumentsQuery,
} from '#kb-agent/documents/data-access/documents';
import { CollectionDocumentsComponent } from './collection-documents.component';

const COLLECTION: Collection = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  name: 'Contracts',
  description: null,
  access: 'Contributor',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

const DOCUMENT: CollectionDocument = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  collectionId: COLLECTION.id,
  name: 'Contract.pdf',
  format: 'Pdf',
  sizeBytes: 3 * 1024 * 1024 + 1,
  status: 'Pending',
  failureReason: null,
  access: 'Contributor',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

const UPLOAD = { name: 'documents.documents.upload' };
const DELETE = { name: 'documents.documents.delete.action' };

function fakeDocumentsFacade(documents: CollectionDocument[]) {
  const query = signal<DocumentsQuery>(DEFAULT_DOCUMENTS_QUERY);
  return {
    documents: signal(documents).asReadonly(),
    totalCount: signal(documents.length).asReadonly(),
    query: query.asReadonly(),
    loading: signal(false).asReadonly(),
    uploading: signal(false).asReadonly(),
    open: vi.fn(() => Promise.resolve()),
    close: vi.fn(() => Promise.resolve()),
    search: vi.fn((next: DocumentsQuery) => {
      query.set(next);
      return Promise.resolve();
    }),
    upload: vi.fn(() => Promise.resolve(DOCUMENT)),
    delete: vi.fn(() => Promise.resolve()),
  };
}

async function renderPage(
  documents: CollectionDocument[],
  collection: Collection = COLLECTION,
) {
  const documentsFacade = fakeDocumentsFacade(documents);
  const collectionsFacade = { read: vi.fn(() => Promise.resolve(collection)) };
  const { fixture } = await render(CollectionDocumentsComponent, {
    providers: [
      provideTranslateService(),
      {
        provide: ActivatedRoute,
        useValue: {
          snapshot: {
            paramMap: convertToParamMap({ collectionId: COLLECTION.id }),
          },
        },
      },
      { provide: CollectionsFacade, useValue: collectionsFacade },
      { provide: DocumentsFacade, useValue: documentsFacade },
    ],
  });
  return { documentsFacade, collectionsFacade, fixture };
}

function rowOf(name: string): HTMLElement {
  const row = screen.getByRole('cell', { name }).closest('tr');
  if (row === null) {
    throw new Error(`No row for ${name}`);
  }
  return row;
}

describe('CollectionDocumentsComponent', () => {
  it('opens the collection of the route and shows its name', async () => {
    const { documentsFacade, collectionsFacade } = await renderPage([]);

    expect(collectionsFacade.read).toHaveBeenCalledWith(COLLECTION.id);
    expect(documentsFacade.open).toHaveBeenCalledWith(COLLECTION.id);
    expect(
      await screen.findByRole('heading', { name: 'Contracts' }),
    ).toBeTruthy();
  });

  it('shows the documents with their format, size and status', async () => {
    await renderPage([DOCUMENT]);

    const row = within(rowOf('Contract.pdf'));
    expect(row.getByText('documents.documents.formats.Pdf')).toBeTruthy();
    expect(row.getByText('documents.documents.size.megabytes')).toBeTruthy();
    expect(row.getByText('documents.documents.statuses.Pending')).toBeTruthy();
  });

  it('shows why the ingestion of a failed document failed', async () => {
    await renderPage([
      { ...DOCUMENT, status: 'Failed', failureReason: 'Unreadable' },
    ]);

    const row = within(rowOf('Contract.pdf'));
    expect(row.getByText('documents.documents.statuses.Failed')).toBeTruthy();
    expect(
      row.getByText('documents.documents.failureReasons.Unreadable'),
    ).toBeTruthy();
  });

  it('stops following the progress when the page is left', async () => {
    const { documentsFacade, fixture } = await renderPage([]);

    fixture.destroy();

    expect(documentsFacade.close).toHaveBeenCalled();
  });

  it('uploads the file the user chooses', async () => {
    const { documentsFacade } = await renderPage([]);
    const file = new File(['%PDF-1.7'], 'Contract.pdf');
    await screen.findByRole('button', UPLOAD);
    const input = document.querySelector<HTMLInputElement>('input[type=file]');
    if (input === null) {
      throw new Error('No file input');
    }

    fireEvent.change(input, { target: { files: [file] } });

    await vi.waitFor(() =>
      expect(documentsFacade.upload).toHaveBeenCalledWith(file),
    );
  });

  it('offers no upload, rename or delete to a viewer', async () => {
    await renderPage([{ ...DOCUMENT, access: 'Viewer' }], {
      ...COLLECTION,
      access: 'Viewer',
    });

    await screen.findByRole('heading', { name: 'Contracts' });
    expect(screen.queryByRole('button', UPLOAD)).toBeNull();
    expect(within(rowOf('Contract.pdf')).queryAllByRole('button')).toEqual([]);
  });

  it('sorts by name when the user sorts the name column', async () => {
    const { documentsFacade } = await renderPage([DOCUMENT]);

    fireEvent.click(
      screen.getByRole('button', { name: 'documents.documents.fields.name' }),
    );

    expect(documentsFacade.search).toHaveBeenLastCalledWith({
      ...DEFAULT_DOCUMENTS_QUERY,
      sort: 'NameAsc',
      offset: 0,
    });
  });

  it('deletes a document once the user confirms', async () => {
    const { documentsFacade } = await renderPage([DOCUMENT]);

    fireEvent.click(within(rowOf('Contract.pdf')).getByRole('button', DELETE));
    fireEvent.click(
      await screen.findByRole('button', {
        name: 'documents.documents.delete.confirm',
      }),
    );

    await vi.waitFor(() =>
      expect(documentsFacade.delete).toHaveBeenCalledWith(DOCUMENT),
    );
  });

  it('shows the empty state when the collection holds no document', async () => {
    await renderPage([]);

    expect(screen.getByText('documents.documents.empty')).toBeTruthy();
  });
});
