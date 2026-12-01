import { TestBed } from '@angular/core/testing';
import { DocumentsApiService } from './documents-api.service';
import { DocumentsHubService } from './documents-hub.service';
import { DEFAULT_DOCUMENTS_QUERY, DocumentsFacade } from './documents.facade';
import { DocumentResponse } from './schemas/document.schema';
import { DocumentStatusChangedMessage } from './schemas/document-status-changed.schema';
import { SearchDocumentsResponse } from './schemas/search-documents.schema';

const COLLECTION_ID = '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c';

const DOCUMENT: DocumentResponse = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  collectionId: COLLECTION_ID,
  name: 'Contract.pdf',
  format: 'Pdf',
  sizeBytes: 2048,
  status: 'Pending',
  failureReason: null,
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

type DocumentsApi = Pick<
  DocumentsApiService,
  'searchDocuments' | 'uploadDocument' | 'updateDocument' | 'deleteDocument'
>;

function page(
  items: DocumentResponse[],
  totalCount = items.length,
): SearchDocumentsResponse {
  return { items, totalCount, offset: 0, limit: 20 };
}

function fakeApi(pages: SearchDocumentsResponse[]) {
  return {
    searchDocuments: vi.fn<DocumentsApi['searchDocuments']>(() =>
      Promise.resolve(pages.shift() ?? page([])),
    ),
    uploadDocument: vi.fn<DocumentsApi['uploadDocument']>(() =>
      Promise.resolve(DOCUMENT),
    ),
    updateDocument: vi.fn<DocumentsApi['updateDocument']>(() =>
      Promise.resolve({ ...DOCUMENT, version: 813 }),
    ),
    deleteDocument: vi.fn(() => Promise.resolve()),
  } satisfies DocumentsApi;
}

type DocumentsHub = Pick<DocumentsHubService, 'watch' | 'unwatch'>;

function fakeHub() {
  let listener: ((change: DocumentStatusChangedMessage) => void) | null = null;
  return {
    watch: vi.fn<DocumentsHub['watch']>((_collectionId, received) => {
      listener = received;
      return Promise.resolve();
    }),
    unwatch: vi.fn<DocumentsHub['unwatch']>(() => Promise.resolve()),
    emit: (change: DocumentStatusChangedMessage) => listener?.(change),
  } satisfies DocumentsHub & {
    emit: (change: DocumentStatusChangedMessage) => void;
  };
}

function createFacade(
  api: DocumentsApi,
  hub: DocumentsHub = fakeHub(),
): DocumentsFacade {
  TestBed.configureTestingModule({
    providers: [
      { provide: DocumentsApiService, useValue: api },
      { provide: DocumentsHubService, useValue: hub },
    ],
  });
  return TestBed.inject(DocumentsFacade);
}

describe('DocumentsFacade', () => {
  it('opens a collection with the default search, sending a blank text as no filter', async () => {
    const api = fakeApi([page([DOCUMENT], 41)]);
    const facade = createFacade(api);

    await facade.open(COLLECTION_ID);

    expect(api.searchDocuments).toHaveBeenCalledWith(
      { collectionId: COLLECTION_ID, status: null, search: null },
      { offset: 0, limit: 20, sort: 'CreatedAtDesc' },
    );
    expect(facade.documents()).toEqual([DOCUMENT]);
    expect(facade.totalCount()).toBe(41);
    expect(facade.query()).toEqual(DEFAULT_DOCUMENTS_QUERY);
  });

  it('applies the status changes of the open collection to its documents', async () => {
    const hub = fakeHub();
    const facade = createFacade(fakeApi([page([DOCUMENT])]), hub);
    await facade.open(COLLECTION_ID);

    hub.emit({
      documentId: DOCUMENT.id,
      collectionId: COLLECTION_ID,
      status: 'Failed',
      failureReason: 'NoText',
      version: 815,
    });

    expect(hub.watch.mock.lastCall?.[0]).toBe(COLLECTION_ID);
    expect(facade.documents()).toEqual([
      { ...DOCUMENT, status: 'Failed', failureReason: 'NoText', version: 815 },
    ]);
  });

  it('loads the documents even when their progress cannot be followed', async () => {
    const hub = fakeHub();
    hub.watch.mockRejectedValueOnce(new Error('unreachable'));
    const facade = createFacade(fakeApi([page([DOCUMENT])]), hub);

    await expect(facade.open(COLLECTION_ID)).rejects.toThrow('unreachable');
    expect(facade.documents()).toEqual([DOCUMENT]);
  });

  it('stops following the progress when closed', async () => {
    const hub = fakeHub();
    const facade = createFacade(fakeApi([]), hub);
    await facade.open(COLLECTION_ID);

    await facade.close();

    expect(hub.unwatch).toHaveBeenCalled();
  });

  it('sends the trimmed text of the search', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);
    await facade.open(COLLECTION_ID);

    await facade.search({ ...DEFAULT_DOCUMENTS_QUERY, search: ' contr ' });

    expect(api.searchDocuments).toHaveBeenLastCalledWith(
      { collectionId: COLLECTION_ID, status: null, search: 'contr' },
      { offset: 0, limit: 20, sort: 'CreatedAtDesc' },
    );
  });

  it('uploads a file to the open collection and reloads the page', async () => {
    const api = fakeApi([page([]), page([DOCUMENT])]);
    const facade = createFacade(api);
    await facade.open(COLLECTION_ID);
    const file = new File(['%PDF-1.7'], 'Contract.pdf');

    const upload = facade.upload(file);

    expect(facade.uploading()).toBe(true);
    await expect(upload).resolves.toEqual(DOCUMENT);
    expect(api.uploadDocument).toHaveBeenCalledWith(COLLECTION_ID, file);
    expect(facade.documents()).toEqual([DOCUMENT]);
    expect(facade.uploading()).toBe(false);
  });

  it('stops uploading when the backend refuses the file', async () => {
    const api = fakeApi([]);
    api.uploadDocument.mockRejectedValueOnce(new Error('refused'));
    const facade = createFacade(api);
    await facade.open(COLLECTION_ID);

    await expect(facade.upload(new File([''], 'a.exe'))).rejects.toThrow(
      'refused',
    );
    expect(facade.uploading()).toBe(false);
  });

  it('refuses to upload before a collection is open', async () => {
    const facade = createFacade(fakeApi([]));

    await expect(facade.upload(new File([''], 'a.pdf'))).rejects.toThrow(
      'No collection is open.',
    );
  });

  it('renames a document from the version the user saw', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);
    await facade.open(COLLECTION_ID);

    await facade.rename(DOCUMENT, 'Signed.pdf');

    expect(api.updateDocument).toHaveBeenCalledWith(DOCUMENT.id, {
      name: 'Signed.pdf',
      version: 812,
    });
  });

  it('goes back one page when a deletion leaves the current page empty', async () => {
    const api = fakeApi([
      page([]),
      page([DOCUMENT], 21),
      page([], 20),
      page([DOCUMENT]),
    ]);
    const facade = createFacade(api);
    await facade.open(COLLECTION_ID);
    await facade.search({ ...DEFAULT_DOCUMENTS_QUERY, offset: 20 });

    await facade.delete(DOCUMENT);

    expect(api.deleteDocument).toHaveBeenCalledWith(DOCUMENT.id);
    expect(facade.query().offset).toBe(0);
    expect(facade.documents()).toEqual([DOCUMENT]);
  });
});
