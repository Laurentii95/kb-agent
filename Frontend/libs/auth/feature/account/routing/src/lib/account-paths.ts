/**
 * The route segments of the account pages; `confirmEmail`, `resetPassword` and `acceptInvitation` are also the pages
 * the backend links to in its emails.
 */
export const ACCOUNT_SEGMENTS = {
  home: '',
  login: 'login',
  twoFactor: 'two-factor',
  signUp: 'sign-up',
  confirmEmail: 'confirm-email',
  forgotPassword: 'forgot-password',
  resetPassword: 'reset-password',
  acceptInvitation: 'accept-invitation',
  noTenant: 'no-workspace',
  createTenant: 'workspaces/new',
} as const;

/**
 * The absolute paths of the account pages, for links and redirects.
 */
export const ACCOUNT_PATHS = {
  home: `/${ACCOUNT_SEGMENTS.home}`,
  login: `/${ACCOUNT_SEGMENTS.login}`,
  twoFactor: `/${ACCOUNT_SEGMENTS.twoFactor}`,
  signUp: `/${ACCOUNT_SEGMENTS.signUp}`,
  confirmEmail: `/${ACCOUNT_SEGMENTS.confirmEmail}`,
  forgotPassword: `/${ACCOUNT_SEGMENTS.forgotPassword}`,
  resetPassword: `/${ACCOUNT_SEGMENTS.resetPassword}`,
  acceptInvitation: `/${ACCOUNT_SEGMENTS.acceptInvitation}`,
  noTenant: `/${ACCOUNT_SEGMENTS.noTenant}`,
  createTenant: `/${ACCOUNT_SEGMENTS.createTenant}`,
} as const;
