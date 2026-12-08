/**
 * The translation key of the name of each role a user can have in a tenant.
 */
export const ROLE_LABELS = {
  Owner: 'admin.roles.Owner',
  Admin: 'admin.roles.Admin',
  Member: 'admin.roles.Member',
} as const;

/**
 * A role a user can have in a tenant.
 */
export type RoleName = keyof typeof ROLE_LABELS;
