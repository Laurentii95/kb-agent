import { Routes } from '@angular/router';
import {
  ACCOUNT_SEGMENTS,
  authGuard,
  guestGuard,
  noTenantGuard,
} from '#kb-agent/auth/feature/account/routing';
import { AUDIT_SEGMENTS } from '#kb-agent/admin/feature/audit/routing';
import { INVITATIONS_SEGMENTS } from '#kb-agent/admin/feature/invitations/routing';
import { LLM_SETTINGS_SEGMENTS } from '#kb-agent/admin/feature/llm-settings/routing';
import { MEMBERS_SEGMENTS } from '#kb-agent/admin/feature/members/routing';
import { PROFILE_SEGMENTS } from '#kb-agent/auth/feature/profile/routing';

const ANY_OTHER_PATH = '**';

export const routes: Routes = [
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./admin-shell/admin-shell.component').then(
        (module) => module.AdminShellComponent,
      ),
    children: [
      {
        path: ACCOUNT_SEGMENTS.home,
        pathMatch: 'full',
        title: 'auth.account.session.title',
        data: { breadcrumb: 'auth.account.session.title' },
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.SessionComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.createTenant,
        title: 'auth.account.createTenant.title',
        data: { breadcrumb: 'auth.account.createTenant.title' },
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.CreateTenantComponent,
          ),
      },
      {
        path: PROFILE_SEGMENTS.profile,
        title: 'auth.profile.title',
        data: { breadcrumb: 'auth.profile.title' },
        loadComponent: () =>
          import('#kb-agent/auth/feature/profile').then(
            (module) => module.ProfileComponent,
          ),
      },
      {
        path: LLM_SETTINGS_SEGMENTS.llmSettings,
        title: 'admin.llmSettings.title',
        data: { breadcrumb: 'admin.llmSettings.title' },
        loadComponent: () =>
          import('#kb-agent/admin/feature/llm-settings').then(
            (module) => module.LlmSettingsComponent,
          ),
      },
      {
        path: MEMBERS_SEGMENTS.members,
        title: 'admin.members.title',
        data: { breadcrumb: 'admin.members.title' },
        loadComponent: () =>
          import('#kb-agent/admin/feature/members').then(
            (module) => module.MembersComponent,
          ),
      },
      {
        path: INVITATIONS_SEGMENTS.invitations,
        title: 'admin.invitations.title',
        data: { breadcrumb: 'admin.invitations.title' },
        loadComponent: () =>
          import('#kb-agent/admin/feature/invitations').then(
            (module) => module.InvitationsComponent,
          ),
      },
      {
        path: AUDIT_SEGMENTS.audit,
        title: 'admin.audit.title',
        data: { breadcrumb: 'admin.audit.title' },
        loadComponent: () =>
          import('#kb-agent/admin/feature/audit').then(
            (module) => module.AuditComponent,
          ),
      },
    ],
  },
  {
    path: '',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('#kb-agent/shared/feature/shell').then(
        (module) => module.AuthLayoutComponent,
      ),
    children: [
      {
        path: ACCOUNT_SEGMENTS.login,
        title: 'auth.account.login.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.LoginComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.twoFactor,
        title: 'auth.account.twoFactor.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.TwoFactorComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.signUp,
        title: 'auth.account.signUp.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.SignUpComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.confirmEmail,
        title: 'auth.account.confirmEmail.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.ConfirmEmailComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.forgotPassword,
        title: 'auth.account.forgotPassword.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.ForgotPasswordComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.resetPassword,
        title: 'auth.account.resetPassword.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.ResetPasswordComponent,
          ),
      },
    ],
  },
  {
    path: '',
    loadComponent: () =>
      import('#kb-agent/shared/feature/shell').then(
        (module) => module.AuthLayoutComponent,
      ),
    children: [
      {
        path: ACCOUNT_SEGMENTS.noTenant,
        canActivate: [noTenantGuard],
        title: 'auth.account.noTenant.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.NoTenantComponent,
          ),
      },
      {
        path: ACCOUNT_SEGMENTS.acceptInvitation,
        title: 'auth.account.acceptInvitation.title',
        loadComponent: () =>
          import('#kb-agent/auth/feature/account').then(
            (module) => module.AcceptInvitationComponent,
          ),
      },
    ],
  },
  { path: ANY_OTHER_PATH, redirectTo: '' },
];
