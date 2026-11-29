/**
 * The route segments of the profile pages.
 */
export const PROFILE_SEGMENTS = {
  profile: 'profile',
} as const;

/**
 * The absolute paths of the profile pages, for links and redirects.
 */
export const PROFILE_PATHS = {
  profile: `/${PROFILE_SEGMENTS.profile}`,
} as const;
