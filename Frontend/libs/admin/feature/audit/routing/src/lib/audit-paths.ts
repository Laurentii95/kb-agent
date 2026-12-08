/**
 * The route segments of the audit trail pages.
 */
export const AUDIT_SEGMENTS = {
  audit: 'audit',
} as const;

/**
 * The absolute paths of the audit trail pages, for links and redirects.
 */
export const AUDIT_PATHS = {
  audit: `/${AUDIT_SEGMENTS.audit}`,
} as const;
