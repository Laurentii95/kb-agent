import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { COLLECTIONS_PATHS } from '#kb-agent/documents/feature/collections/routing';
import { MenuItem } from '#kb-agent/shared/feature/shell';

export const WEB_MENU: readonly MenuItem[] = [
  {
    label: 'auth.account.session.title',
    icon: 'workspaces',
    path: ACCOUNT_PATHS.home,
  },
  {
    label: 'documents.collections.title',
    icon: 'folder',
    path: COLLECTIONS_PATHS.list,
  },
];
