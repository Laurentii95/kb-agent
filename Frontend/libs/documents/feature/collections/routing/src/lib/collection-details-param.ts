import { ParamMap } from '@angular/router';
import * as z from 'zod';

/**
 * The query string parameter of the collections page holding the collection whose details are shown.
 */
export const COLLECTION_DETAILS_PARAM = 'collection';

const COLLECTION_ID = z.uuid();

/**
 * Reads the collection whose details the collections page shows.
 *
 * @param queryParams The query string parameters of the collections page.
 * @returns The identifier of the collection, or `null` when the parameter is missing or not an identifier.
 */
export function collectionDetailsIdFrom(queryParams: ParamMap): string | null {
  const collectionId = COLLECTION_ID.safeParse(
    queryParams.get(COLLECTION_DETAILS_PARAM),
  );
  return collectionId.success ? collectionId.data : null;
}
