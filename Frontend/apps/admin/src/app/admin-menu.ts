import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { MenuItem } from '#kb-agent/shared/feature/shell';

export const ADMIN_MENU: readonly MenuItem[] = [
  {
    label: 'auth.account.session.title',
    icon: 'workspaces',
    path: ACCOUNT_PATHS.home,
  },
];
