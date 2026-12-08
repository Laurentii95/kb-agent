/**
 * The route segments of the invitations pages.
 */
export const INVITATIONS_SEGMENTS = {
  invitations: 'invitations',
} as const;

/**
 * The absolute paths of the invitations pages, for links and redirects.
 */
export const INVITATIONS_PATHS = {
  invitations: `/${INVITATIONS_SEGMENTS.invitations}`,
} as const;
