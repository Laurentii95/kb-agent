import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { DocumentsApiService } from './documents-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const DOCUMENT = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  collectionId: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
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

describe('DocumentsApiService', () => {
  let documentsApiService: DocumentsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    documentsApiService = TestBed.inject(DocumentsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with the filters in the body and the page in the query string', async () => {
    const page = documentsApiService.searchDocuments(
      { collectionId: DOCUMENT.collectionId, status: null, search: 'contr' },
      { offset: 20, limit: 20, sort: 'NameAsc' },
    );
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/documents/search',
    );
    request.flush({ items: [DOCUMENT], totalCount: 21, offset: 20, limit: 20 });

    expect(request.request.body).toEqual({
      collectionId: DOCUMENT.collectionId,
      status: null,
      search: 'contr',
    });
    expect(request.request.params.toString()).toBe(
      'offset=20&limit=20&sort=NameAsc',
    );
    await expect(page).resolves.toEqual({
      items: [DOCUMENT],
      totalCount: 21,
      offset: 20,
      limit: 20,
    });
  });

  it('uploads the file as multipart form data with its collection', async () => {
    const file = new File(['%PDF-1.7'], 'Contract.pdf', {
      type: 'application/pdf',
    });
    const created = documentsApiService.uploadDocument(
      DOCUMENT.collectionId,
      file,
    );
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/documents',
    );
    request.flush(DOCUMENT, { status: 201, statusText: 'Created' });

    const body = request.request.body;
    expect(body).toBeInstanceOf(FormData);
    const form = z.instanceof(FormData).parse(body);
    expect(form.get('collectionId')).toBe(DOCUMENT.collectionId);
    expect(z.instanceof(File).parse(form.get('file')).name).toBe(
      'Contract.pdf',
    );
    await expect(created).resolves.toEqual(DOCUMENT);
  });

  it('renames a document with the version it was read at', async () => {
    const updated = documentsApiService.updateDocument(DOCUMENT.id, {
      name: 'Signed.pdf',
      version: 812,
    });
    const request = http.expectOne(`/api/internal/documents/${DOCUMENT.id}`);
    request.flush({ ...DOCUMENT, name: 'Signed.pdf', version: 813 });

    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ name: 'Signed.pdf', version: 812 });
    await expect(updated).resolves.toMatchObject({ version: 813 });
  });

  it('deletes a document answered with no content', async () => {
    const deleted = documentsApiService.deleteDocument(DOCUMENT.id);
    const request = http.expectOne(`/api/internal/documents/${DOCUMENT.id}`);
    request.flush(null, NO_CONTENT);

    expect(request.request.method).toBe('DELETE');
    await expect(deleted).resolves.toBeUndefined();
  });

  it('rejects a document that does not match the contract', async () => {
    const document = documentsApiService.getDocument(DOCUMENT.id);
    http
      .expectOne(`/api/internal/documents/${DOCUMENT.id}`)
      .flush({ ...DOCUMENT, status: 'Archived' });

    await expect(document).rejects.toBeInstanceOf(z.ZodError);
  });
});
