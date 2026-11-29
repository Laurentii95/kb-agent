import {
  EnvironmentProviders,
  InjectionToken,
  makeEnvironmentProviders,
} from '@angular/core';

export const CLIENT_APPS = ['Web', 'Admin'] as const;
export type ClientApp = (typeof CLIENT_APPS)[number];

/**
 * The app running, sent with the account requests so the links of their emails lead back to it.
 */
export const CLIENT_APP = new InjectionToken<ClientApp>('CLIENT_APP');

/**
 * Tells the account features which app is running.
 *
 * @param app The running app.
 * @returns The providers of the app identity.
 */
export function provideClientApp(app: ClientApp): EnvironmentProviders {
  return makeEnvironmentProviders([{ provide: CLIENT_APP, useValue: app }]);
}
