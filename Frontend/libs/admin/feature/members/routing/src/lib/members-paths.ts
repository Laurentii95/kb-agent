/**
 * The route segments of the members pages.
 */
export const MEMBERS_SEGMENTS = {
  members: 'members',
} as const;

/**
 * The absolute paths of the members pages, for links and redirects.
 */
export const MEMBERS_PATHS = {
  members: `/${MEMBERS_SEGMENTS.members}`,
} as const;
