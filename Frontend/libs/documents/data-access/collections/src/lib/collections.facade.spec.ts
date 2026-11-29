import { TestBed } from '@angular/core/testing';
import { CollectionsApiService } from './collections-api.service';
import {
  CollectionsFacade,
  DEFAULT_COLLECTIONS_QUERY,
} from './collections.facade';
import { CollectionResponse } from './schemas/collection.schema';
import { SearchCollectionsResponse } from './schemas/search-collections.schema';

const COLLECTION: CollectionResponse = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  name: 'Contracts',
  description: null,
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

type CollectionsApi = Pick<
  CollectionsApiService,
  | 'searchCollections'
  | 'getCollection'
  | 'createCollection'
  | 'updateCollection'
  | 'deleteCollection'
>;

function page(
  items: CollectionResponse[],
  totalCount = items.length,
): SearchCollectionsResponse {
  return { items, totalCount, offset: 0, limit: 20 };
}

function fakeApi(pages: SearchCollectionsResponse[]) {
  return {
    searchCollections: vi.fn<CollectionsApi['searchCollections']>(() =>
      Promise.resolve(pages.shift() ?? page([])),
    ),
    getCollection: vi.fn(() => Promise.resolve(COLLECTION)),
    createCollection: vi.fn(() => Promise.resolve(COLLECTION)),
    updateCollection: vi.fn(() =>
      Promise.resolve({ ...COLLECTION, version: 813 }),
    ),
    deleteCollection: vi.fn(() => Promise.resolve()),
  } satisfies CollectionsApi;
}

function createFacade(api: CollectionsApi): CollectionsFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: CollectionsApiService, useValue: api }],
  });
  return TestBed.inject(CollectionsFacade);
}

describe('CollectionsFacade', () => {
  it('shows no collection and the default search before loading', () => {
    const facade = createFacade(fakeApi([]));

    expect(facade.collections()).toEqual([]);
    expect(facade.query()).toEqual(DEFAULT_COLLECTIONS_QUERY);
  });

  it('reads a single collection without changing the current search', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await expect(facade.read(COLLECTION.id)).resolves.toEqual(COLLECTION);

    expect(api.getCollection).toHaveBeenCalledWith(COLLECTION.id);
    expect(api.searchCollections).not.toHaveBeenCalled();
    expect(facade.query()).toEqual(DEFAULT_COLLECTIONS_QUERY);
  });

  it('loads the page of a search, sending a blank text as no filter', async () => {
    const api = fakeApi([page([COLLECTION], 41)]);
    const facade = createFacade(api);

    await facade.search({
      ...DEFAULT_COLLECTIONS_QUERY,
      search: '  ',
      offset: 20,
    });

    expect(api.searchCollections).toHaveBeenCalledWith(
      { search: null },
      { offset: 20, limit: 20, sort: 'NameAsc' },
    );
    expect(facade.collections()).toEqual([COLLECTION]);
    expect(facade.totalCount()).toBe(41);
  });

  it('sends the trimmed text of the search', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await facade.search({ ...DEFAULT_COLLECTIONS_QUERY, search: ' contr ' });

    expect(api.searchCollections).toHaveBeenCalledWith(
      { search: 'contr' },
      expect.anything(),
    );
  });

  it('reloads the current page after creating a collection', async () => {
    const api = fakeApi([page([COLLECTION])]);
    const facade = createFacade(api);

    const created = await facade.create({
      name: 'Contracts',
      description: null,
    });

    expect(created).toEqual(COLLECTION);
    expect(facade.collections()).toEqual([COLLECTION]);
  });

  it('updates a collection from the version the user saw', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await facade.update(COLLECTION, { name: 'Invoices', description: 'Paid' });

    expect(api.updateCollection).toHaveBeenCalledWith(COLLECTION.id, {
      name: 'Invoices',
      description: 'Paid',
      version: 812,
    });
  });

  it('goes back one page when a deletion leaves the current page empty', async () => {
    const api = fakeApi([
      page([COLLECTION], 21),
      page([], 20),
      page([COLLECTION], 20),
    ]);
    const facade = createFacade(api);
    await facade.search({ ...DEFAULT_COLLECTIONS_QUERY, offset: 20 });

    await facade.delete(COLLECTION);

    expect(api.deleteCollection).toHaveBeenCalledWith(COLLECTION.id);
    expect(facade.query().offset).toBe(0);
    expect(facade.collections()).toEqual([COLLECTION]);
  });

  it('stops loading when the search fails', async () => {
    const api = fakeApi([]);
    api.searchCollections.mockRejectedValueOnce(new Error('offline'));
    const facade = createFacade(api);

    await expect(facade.search(DEFAULT_COLLECTIONS_QUERY)).rejects.toThrow(
      'offline',
    );

    expect(facade.loading()).toBe(false);
  });
});
