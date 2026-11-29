/**
 * The route parameter holding the identifier of the collection a page shows.
 */
export const COLLECTION_ID_PARAM = 'collectionId';

/**
 * The route segments of the collection pages.
 */
export const COLLECTIONS_SEGMENTS = {
  list: 'collections',
  documents: `collections/:${COLLECTION_ID_PARAM}`,
} as const;

/**
 * The absolute paths of the collection pages, for links and redirects.
 */
export const COLLECTIONS_PATHS = {
  list: `/${COLLECTIONS_SEGMENTS.list}`,
} as const;

/**
 * The absolute path of the page listing the documents of a collection.
 *
 * @param collectionId The identifier of the collection.
 * @returns The path of the page.
 */
export function collectionDocumentsPath(collectionId: string): string {
  return `${COLLECTIONS_PATHS.list}/${collectionId}`;
}
