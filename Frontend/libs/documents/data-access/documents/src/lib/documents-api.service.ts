import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  GET_DOCUMENT_RESPONSE,
  GetDocumentResponse,
} from './schemas/get-document.schema';
import {
  DocumentSort,
  SEARCH_DOCUMENTS_RESPONSE,
  SearchDocumentsRequest,
  SearchDocumentsResponse,
} from './schemas/search-documents.schema';
import {
  UPDATE_DOCUMENT_RESPONSE,
  UpdateDocumentRequest,
  UpdateDocumentResponse,
} from './schemas/update-document.schema';
import {
  UPLOAD_DOCUMENT_RESPONSE,
  UploadDocumentResponse,
} from './schemas/upload-document.schema';

const DOCUMENTS_ROUTE_GROUP = '/documents';
const COLLECTION_ID_FIELD = 'collectionId';
const FILE_FIELD = 'file';

/**
 * The page and the sort order of a search, sent in the query string.
 */
export interface DocumentsSearchPage {
  offset: number;
  limit: number;
  sort: DocumentSort;
}

/**
 * Calls the endpoints of the backend documents route group.
 */
@Injectable({ providedIn: 'root' })
export class DocumentsApiService extends BackendHttpService {
  constructor() {
    super(DOCUMENTS_ROUTE_GROUP);
  }

  /**
   * Searches the documents of a collection the signed-in user has a grant on.
   *
   * @param request The collection and the filters of the search.
   * @param page The page and the sort order.
   * @returns One page of the documents found, with their total number.
   */
  public searchDocuments(
    request: SearchDocumentsRequest,
    page: DocumentsSearchPage,
  ): Promise<SearchDocumentsResponse> {
    return this.post('/search', request, SEARCH_DOCUMENTS_RESPONSE, {
      ...page,
    });
  }

  /**
   * Reads a document of a collection the signed-in user has a grant on.
   *
   * @param id The identifier of the document.
   * @returns The document, with the access of the user.
   */
  public getDocument(id: string): Promise<GetDocumentResponse> {
    return this.get(`/${id}`, GET_DOCUMENT_RESPONSE);
  }

  /**
   * Uploads a file as a new document of a collection.
   *
   * @param collectionId The collection the document is uploaded to.
   * @param file The file chosen by the user.
   * @returns The created document, waiting for its ingestion.
   */
  public uploadDocument(
    collectionId: string,
    file: File,
  ): Promise<UploadDocumentResponse> {
    const body = new FormData();
    body.append(COLLECTION_ID_FIELD, collectionId);
    body.append(FILE_FIELD, file, file.name);
    return this.post('', body, UPLOAD_DOCUMENT_RESPONSE);
  }

  /**
   * Replaces the name of a document.
   *
   * @param id The identifier of the document.
   * @param request The new name, with the version it was read at.
   * @returns The updated document, with its new version.
   */
  public updateDocument(
    id: string,
    request: UpdateDocumentRequest,
  ): Promise<UpdateDocumentResponse> {
    return this.put(`/${id}`, request, UPDATE_DOCUMENT_RESPONSE);
  }

  /**
   * Deletes a document and its file.
   *
   * @param id The identifier of the document.
   * @returns Resolves when the document is deleted.
   */
  public deleteDocument(id: string): Promise<void> {
    return this.delete(`/${id}`, NO_CONTENT);
  }
}
