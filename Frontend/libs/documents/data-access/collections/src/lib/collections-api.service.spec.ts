import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { CollectionsApiService } from './collections-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const COLLECTION = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  name: 'Contracts',
  description: null,
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

describe('CollectionsApiService', () => {
  let collectionsApiService: CollectionsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    collectionsApiService = TestBed.inject(CollectionsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with the filters in the body and the page in the query string', async () => {
    const page = collectionsApiService.searchCollections(
      { search: 'contr' },
      { offset: 20, limit: 20, sort: 'NameDesc' },
    );
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/collections/search',
    );
    request.flush({
      items: [COLLECTION],
      totalCount: 21,
      offset: 20,
      limit: 20,
    });

    expect(request.request.body).toEqual({ search: 'contr' });
    expect(request.request.params.toString()).toBe(
      'offset=20&limit=20&sort=NameDesc',
    );
    await expect(page).resolves.toEqual({
      items: [COLLECTION],
      totalCount: 21,
      offset: 20,
      limit: 20,
    });
  });

  it('rejects a collection that does not match the contract', async () => {
    const collection = collectionsApiService.getCollection(COLLECTION.id);
    http
      .expectOne(`/api/internal/collections/${COLLECTION.id}`)
      .flush({ ...COLLECTION, access: 'Owner' });

    await expect(collection).rejects.toBeInstanceOf(z.ZodError);
  });

  it('creates a collection at the root of the route group', async () => {
    const created = collectionsApiService.createCollection({
      name: 'Contracts',
      description: null,
    });
    const request = http.expectOne({
      method: 'POST',
      url: '/api/internal/collections',
    });
    request.flush(COLLECTION);

    expect(request.request.body).toEqual({
      name: 'Contracts',
      description: null,
    });
    await expect(created).resolves.toEqual(COLLECTION);
  });

  it('replaces a collection with the version it was read at', async () => {
    const updated = collectionsApiService.updateCollection(COLLECTION.id, {
      name: 'Invoices',
      description: 'Paid',
      version: 812,
    });
    const request = http.expectOne({
      method: 'PUT',
      url: `/api/internal/collections/${COLLECTION.id}`,
    });
    request.flush({ ...COLLECTION, name: 'Invoices', version: 813 });

    expect(request.request.body).toEqual({
      name: 'Invoices',
      description: 'Paid',
      version: 812,
    });
    await expect(updated).resolves.toMatchObject({ version: 813 });
  });

  it('deletes a collection', async () => {
    const deleted = collectionsApiService.deleteCollection(COLLECTION.id);
    http
      .expectOne({
        method: 'DELETE',
        url: `/api/internal/collections/${COLLECTION.id}`,
      })
      .flush(null, NO_CONTENT);

    await expect(deleted).resolves.toBeUndefined();
  });
});
