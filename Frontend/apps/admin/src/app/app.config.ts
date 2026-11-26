import {
  ApplicationConfig,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideBackendHttp } from '#kb-agent/shared/data-access/http';
import { provideI18n } from '#kb-agent/shared/util/i18n';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    provideBackendHttp(),
    provideRouter(routes),
    provideI18n(),
  ],
};
