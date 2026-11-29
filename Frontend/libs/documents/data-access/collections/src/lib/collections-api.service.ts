import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  CREATE_COLLECTION_RESPONSE,
  CreateCollectionRequest,
  CreateCollectionResponse,
} from './schemas/create-collection.schema';
import {
  GET_COLLECTION_RESPONSE,
  GetCollectionResponse,
} from './schemas/get-collection.schema';
import {
  CollectionSort,
  SEARCH_COLLECTIONS_RESPONSE,
  SearchCollectionsRequest,
  SearchCollectionsResponse,
} from './schemas/search-collections.schema';
import {
  UPDATE_COLLECTION_RESPONSE,
  UpdateCollectionRequest,
  UpdateCollectionResponse,
} from './schemas/update-collection.schema';

const COLLECTIONS_ROUTE_GROUP = '/collections';

/**
 * The page and the sort order of a search, sent in the query string.
 */
export interface SearchPage {
  offset: number;
  limit: number;
  sort: CollectionSort;
}

/**
 * Calls the endpoints of the backend collections route group.
 */
@Injectable({ providedIn: 'root' })
export class CollectionsApiService extends BackendHttpService {
  constructor() {
    super(COLLECTIONS_ROUTE_GROUP);
  }

  /**
   * Searches the collections the signed-in user has a grant on.
   *
   * @param request The filters of the search.
   * @param page The page and the sort order.
   * @returns One page of the collections found, with their total number.
   */
  public searchCollections(
    request: SearchCollectionsRequest,
    page: SearchPage,
  ): Promise<SearchCollectionsResponse> {
    return this.post('/search', request, SEARCH_COLLECTIONS_RESPONSE, {
      ...page,
    });
  }

  /**
   * Reads a collection the signed-in user has a grant on.
   *
   * @param id The identifier of the collection.
   * @returns The collection, with the access of the user.
   */
  public getCollection(id: string): Promise<GetCollectionResponse> {
    return this.get(`/${id}`, GET_COLLECTION_RESPONSE);
  }

  /**
   * Creates a collection managed by the signed-in user.
   *
   * @param request The name and the description.
   * @returns The created collection.
   */
  public createCollection(
    request: CreateCollectionRequest,
  ): Promise<CreateCollectionResponse> {
    return this.post('', request, CREATE_COLLECTION_RESPONSE);
  }

  /**
   * Replaces the name and the description of a collection.
   *
   * @param id The identifier of the collection.
   * @param request The complete record, with the version it was read at.
   * @returns The updated collection, with its new version.
   */
  public updateCollection(
    id: string,
    request: UpdateCollectionRequest,
  ): Promise<UpdateCollectionResponse> {
    return this.put(`/${id}`, request, UPDATE_COLLECTION_RESPONSE);
  }

  /**
   * Deletes a collection and its grants.
   *
   * @param id The identifier of the collection.
   * @returns Resolves when the collection is deleted.
   */
  public deleteCollection(id: string): Promise<void> {
    return this.delete(`/${id}`, NO_CONTENT);
  }
}
