/**
 * The route segments of the collection pages.
 */
export const COLLECTIONS_SEGMENTS = {
  list: 'collections',
} as const;

/**
 * The absolute paths of the collection pages, for links and redirects.
 */
export const COLLECTIONS_PATHS = {
  list: `/${COLLECTIONS_SEGMENTS.list}`,
} as const;
