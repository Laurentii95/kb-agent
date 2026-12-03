import { signal } from '@angular/core';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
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
  await render(CollectionDocumentsComponent, {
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
  return { documentsFacade, collectionsFacade };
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

  it('shows the description of the collection', async () => {
    await renderPage([], { ...COLLECTION, description: 'Signed contracts' });

    expect(await screen.findByText('Signed contracts')).toBeTruthy();
  });

  it('offers the upload to a contributor', async () => {
    await renderPage([]);

    expect(await screen.findByRole('button', UPLOAD)).toBeTruthy();
  });

  it('offers no upload to a viewer', async () => {
    await renderPage([DOCUMENT], { ...COLLECTION, access: 'Viewer' });

    await screen.findByRole('heading', { name: 'Contracts' });
    expect(screen.queryByRole('button', UPLOAD)).toBeNull();
  });
});
