import { Injectable, Signal, signal } from '@angular/core';
import { DocumentsApiService } from './documents-api.service';
import { DocumentsHubService } from './documents-hub.service';
import { DocumentResponse } from './schemas/document.schema';
import { DocumentStatusChangedMessage } from './schemas/document-status-changed.schema';
import { DocumentSort } from './schemas/search-documents.schema';

/**
 * A document of a collection the signed-in user has a grant on, with the level of that grant.
 */
export type CollectionDocument = DocumentResponse;

/**
 * The search the list of documents shows: a text the names contain, the page and the sort order.
 */
export interface DocumentsQuery {
  search: string;
  offset: number;
  limit: number;
  sort: DocumentSort;
}

/**
 * The search shown before the user changes it: every document, newest first, first page.
 */
export const DEFAULT_DOCUMENTS_QUERY: DocumentsQuery = {
  search: '',
  offset: 0,
  limit: 20,
  sort: 'CreatedAtDesc',
};

/**
 * The documents of one collection: the page of the current search, kept up to date with the progress of their
 * ingestion, and their upload, renaming and deletion.
 */
@Injectable({ providedIn: 'root' })
export class DocumentsFacade {
  /**
   * The documents of the current page.
   */
  public readonly documents: Signal<readonly CollectionDocument[]>;

  /**
   * The number of documents found by the current search, on every page.
   */
  public readonly totalCount: Signal<number>;

  /**
   * The current search.
   */
  public readonly query: Signal<DocumentsQuery>;

  /**
   * Whether a page is being loaded.
   */
  public readonly loading: Signal<boolean>;

  /**
   * Whether a file is being uploaded.
   */
  public readonly uploading: Signal<boolean>;

  private readonly _collectionId = signal<string | null>(null);
  private readonly _documents = signal<readonly CollectionDocument[]>([]);
  private readonly _totalCount = signal(0);
  private readonly _query = signal<DocumentsQuery>(DEFAULT_DOCUMENTS_QUERY);
  private readonly _loading = signal(false);
  private readonly _uploading = signal(false);

  constructor(
    private readonly _documentsApiService: DocumentsApiService,
    private readonly _documentsHubService: DocumentsHubService,
  ) {
    this.documents = this._documents.asReadonly();
    this.totalCount = this._totalCount.asReadonly();
    this.query = this._query.asReadonly();
    this.loading = this._loading.asReadonly();
    this.uploading = this._uploading.asReadonly();
  }

  /**
   * Shows the documents of a collection, with the default search, and follows the progress of their ingestion.
   *
   * @param collectionId The collection.
   * @returns Resolves when the first page is loaded; rejects, after loading it, when the progress cannot be followed.
   */
  public async open(collectionId: string): Promise<void> {
    this._collectionId.set(collectionId);
    this._documents.set([]);
    this._totalCount.set(0);
    this._query.set(DEFAULT_DOCUMENTS_QUERY);
    try {
      await this._documentsHubService.watch(collectionId, (change) =>
        this._applyStatus(change),
      );
    } finally {
      await this._load();
    }
  }

  /**
   * Stops following the progress of the documents of the open collection.
   *
   * @returns Resolves when the progress is no longer followed.
   */
  public async close(): Promise<void> {
    await this._documentsHubService.unwatch();
  }

  /**
   * Loads the page of a search in the open collection.
   *
   * @param query The search, its page and its sort order.
   * @returns Resolves when the page is loaded.
   */
  public async search(query: DocumentsQuery): Promise<void> {
    this._query.set(query);
    await this._load();
  }

  /**
   * Uploads a file to the open collection and reloads the current page.
   *
   * @param file The file chosen by the user.
   * @returns The created document; rejects with an `ApiProblemError` when the backend refuses the file.
   */
  public async upload(file: File): Promise<CollectionDocument> {
    this._uploading.set(true);
    try {
      const document = await this._documentsApiService.uploadDocument(
        this._openCollectionId(),
        file,
      );
      await this._load();
      return document;
    } finally {
      this._uploading.set(false);
    }
  }

  /**
   * Saves the new name of a document, from the version the user saw, and reloads the current page.
   *
   * @param document The document as the user saw it.
   * @param name The new name.
   * @returns The updated document; rejects with an `ApiProblemError` when the backend refuses it, also when someone
   * changed the document in the meantime.
   */
  public async rename(
    document: CollectionDocument,
    name: string,
  ): Promise<CollectionDocument> {
    const updated = await this._documentsApiService.updateDocument(
      document.id,
      { name, version: document.version },
    );
    await this._load();
    return updated;
  }

  /**
   * Deletes a document and reloads the current page, or the one before when the current page is left empty.
   *
   * @param document The document to delete.
   * @returns Resolves when the document is deleted; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async delete(document: CollectionDocument): Promise<void> {
    await this._documentsApiService.deleteDocument(document.id);
    await this._load();
  }

  private async _load(): Promise<void> {
    this._loading.set(true);
    try {
      await this._loadPage();
      if (this._documents().length === 0 && this._query().offset > 0) {
        this._query.update((query) => ({
          ...query,
          offset: Math.max(0, query.offset - query.limit),
        }));
        await this._loadPage();
      }
    } finally {
      this._loading.set(false);
    }
  }

  private async _loadPage(): Promise<void> {
    const { search, ...page } = this._query();
    const text = search.trim();
    const result = await this._documentsApiService.searchDocuments(
      {
        collectionId: this._openCollectionId(),
        status: null,
        search: text === '' ? null : text,
      },
      page,
    );
    this._documents.set(result.items);
    this._totalCount.set(result.totalCount);
  }

  private _applyStatus(change: DocumentStatusChangedMessage): void {
    this._documents.update((documents) =>
      documents.map((document) =>
        document.id === change.documentId
          ? {
              ...document,
              status: change.status,
              failureReason: change.failureReason,
              version: change.version,
            }
          : document,
      ),
    );
  }

  private _openCollectionId(): string {
    const collectionId = this._collectionId();
    if (collectionId === null) {
      throw new Error('No collection is open.');
    }
    return collectionId;
  }
}
