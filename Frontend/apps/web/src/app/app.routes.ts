import { Routes } from '@angular/router';
import {
  ACCOUNT_SEGMENTS,
  authGuard,
  guestGuard,
  noTenantGuard,
} from '#kb-agent/auth/feature/account/routing';
import { PROFILE_SEGMENTS } from '#kb-agent/auth/feature/profile/routing';
import { CHAT_SEGMENTS } from '#kb-agent/chat/feature/chat/routing';
import { COLLECTIONS_SEGMENTS } from '#kb-agent/documents/feature/collections/routing';

const ANY_OTHER_PATH = '**';

export const routes: Routes = [
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./web-shell/web-shell.component').then(
        (module) => module.WebShellComponent,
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
        path: CHAT_SEGMENTS.chat,
        title: 'chat.title',
        data: { breadcrumb: 'chat.title' },
        loadComponent: () =>
          import('#kb-agent/chat/feature/chat').then(
            (module) => module.ChatComponent,
          ),
      },
      {
        path: CHAT_SEGMENTS.conversation,
        title: 'chat.title',
        data: { breadcrumb: 'chat.title' },
        loadComponent: () =>
          import('#kb-agent/chat/feature/chat').then(
            (module) => module.ChatComponent,
          ),
      },
      {
        path: COLLECTIONS_SEGMENTS.list,
        title: 'documents.collections.title',
        data: { breadcrumb: 'documents.collections.title' },
        loadComponent: () =>
          import('#kb-agent/documents/feature/collections').then(
            (module) => module.CollectionsComponent,
          ),
      },
      {
        path: COLLECTIONS_SEGMENTS.documents,
        title: 'documents.documents.title',
        data: { breadcrumb: 'documents.documents.title' },
        loadComponent: () =>
          import('#kb-agent/documents/feature/collections').then(
            (module) => module.CollectionDocumentsComponent,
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
    ],
  },
  { path: ANY_OTHER_PATH, redirectTo: '' },
];
