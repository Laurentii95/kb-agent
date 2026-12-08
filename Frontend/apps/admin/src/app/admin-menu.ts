import { AUDIT_PATHS } from '#kb-agent/admin/feature/audit/routing';
import { INVITATIONS_PATHS } from '#kb-agent/admin/feature/invitations/routing';
import { LLM_SETTINGS_PATHS } from '#kb-agent/admin/feature/llm-settings/routing';
import { MEMBERS_PATHS } from '#kb-agent/admin/feature/members/routing';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { MenuItem } from '#kb-agent/shared/feature/shell';

export const ADMIN_MENU: readonly MenuItem[] = [
  {
    label: 'auth.account.session.title',
    icon: 'workspaces',
    path: ACCOUNT_PATHS.home,
  },
  {
    label: 'admin.llmSettings.title',
    icon: 'smart_toy',
    path: LLM_SETTINGS_PATHS.llmSettings,
  },
  {
    label: 'admin.members.title',
    icon: 'group',
    path: MEMBERS_PATHS.members,
  },
  {
    label: 'admin.invitations.title',
    icon: 'person_add',
    path: INVITATIONS_PATHS.invitations,
  },
  {
    label: 'admin.audit.title',
    icon: 'history',
    path: AUDIT_PATHS.audit,
  },
];
