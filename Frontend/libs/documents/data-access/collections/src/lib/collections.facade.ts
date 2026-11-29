import { Injectable, Signal, signal } from '@angular/core';
import { CollectionsApiService } from './collections-api.service';
import { CollectionResponse } from './schemas/collection.schema';
import { CreateCollectionRequest } from './schemas/create-collection.schema';
import { CollectionSort } from './schemas/search-collections.schema';

/**
 * A collection the signed-in user has a grant on, with the level of that grant.
 */
export type Collection = CollectionResponse;

/**
 * The name and the description of a collection, as the user edits them.
 */
export type CollectionChanges = CreateCollectionRequest;

/**
 * The search the list of collections shows: a text the names contain, the page and the sort order.
 */
export interface CollectionsQuery {
  search: string;
  offset: number;
  limit: number;
  sort: CollectionSort;
}

/**
 * The search shown before the user changes it: every collection, sorted by name, first page.
 */
export const DEFAULT_COLLECTIONS_QUERY: CollectionsQuery = {
  search: '',
  offset: 0,
  limit: 20,
  sort: 'NameAsc',
};

/**
 * The collections of the signed-in user: the page of the current search, and their creation, edit and deletion.
 */
@Injectable({ providedIn: 'root' })
export class CollectionsFacade {
  /**
   * The collections of the current page.
   */
  public readonly collections: Signal<readonly Collection[]>;

  /**
   * The number of collections found by the current search, on every page.
   */
  public readonly totalCount: Signal<number>;

  /**
   * The current search.
   */
  public readonly query: Signal<CollectionsQuery>;

  /**
   * Whether a page is being loaded.
   */
  public readonly loading: Signal<boolean>;

  private readonly _collections = signal<readonly Collection[]>([]);
  private readonly _totalCount = signal(0);
  private readonly _query = signal<CollectionsQuery>(DEFAULT_COLLECTIONS_QUERY);
  private readonly _loading = signal(false);

  constructor(private readonly _collectionsApiService: CollectionsApiService) {
    this.collections = this._collections.asReadonly();
    this.totalCount = this._totalCount.asReadonly();
    this.query = this._query.asReadonly();
    this.loading = this._loading.asReadonly();
  }

  /**
   * Loads the page of a search.
   *
   * @param query The search, its page and its sort order.
   * @returns Resolves when the page is loaded.
   */
  public async search(query: CollectionsQuery): Promise<void> {
    this._query.set(query);
    await this._load();
  }

  /**
   * Reads a collection the signed-in user has a grant on, without changing the current search.
   *
   * @param id The identifier of the collection.
   * @returns The collection; rejects with an `ApiProblemError` when it does not exist or the user has no grant on it.
   */
  public read(id: string): Promise<Collection> {
    return this._collectionsApiService.getCollection(id);
  }

  /**
   * Creates a collection, managed by the signed-in user, and reloads the current page.
   *
   * @param changes The name and the description.
   * @returns The created collection; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async create(changes: CollectionChanges): Promise<Collection> {
    const collection =
      await this._collectionsApiService.createCollection(changes);
    await this._load();
    return collection;
  }

  /**
   * Saves the new name and description of a collection, from the version the user saw, and reloads the current page.
   *
   * @param collection The collection as the user saw it.
   * @param changes The new name and description.
   * @returns The updated collection; rejects with an `ApiProblemError` when the backend refuses it, also when someone
   * changed the collection in the meantime.
   */
  public async update(
    collection: Collection,
    changes: CollectionChanges,
  ): Promise<Collection> {
    const updated = await this._collectionsApiService.updateCollection(
      collection.id,
      { ...changes, version: collection.version },
    );
    await this._load();
    return updated;
  }

  /**
   * Deletes a collection and reloads the current page, or the one before when the current page is left empty.
   *
   * @param collection The collection to delete.
   * @returns Resolves when the collection is deleted; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async delete(collection: Collection): Promise<void> {
    await this._collectionsApiService.deleteCollection(collection.id);
    await this._load();
  }

  private async _load(): Promise<void> {
    this._loading.set(true);
    try {
      await this._loadPage();
      if (this._collections().length === 0 && this._query().offset > 0) {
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
    const result = await this._collectionsApiService.searchCollections(
      { search: search.trim() === '' ? null : search.trim() },
      page,
    );
    this._collections.set(result.items);
    this._totalCount.set(result.totalCount);
  }
}
