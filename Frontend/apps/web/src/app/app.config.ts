import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideClientApp } from '#kb-agent/auth/data-access/account';
import { provideProfilePreferences } from '#kb-agent/auth/data-access/profile';
import { provideInternalChatApi } from '#kb-agent/chat/data-access/internal-api';
import { provideBackendHttp } from '#kb-agent/shared/data-access/http';
import { providePreferences } from '#kb-agent/shared/data-access/preferences';
import { provideShell } from '#kb-agent/shared/feature/shell/providers';
import { provideIcons } from '#kb-agent/shared/ui/theme';
import { provideI18n } from '#kb-agent/shared/util/i18n';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideClientApp('Web'),
    provideBackendHttp(),
    provideInternalChatApi(),
    provideRouter(routes),
    provideI18n(),
    providePreferences(),
    provideProfilePreferences(),
    provideIcons(),
    provideShell(),
  ],
};
