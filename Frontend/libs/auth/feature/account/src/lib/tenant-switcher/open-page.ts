import { DOCUMENT, inject, InjectionToken } from '@angular/core';

/**
 * Leaves the running app and loads a page of the site from the server, starting the app again.
 */
export const OPEN_PAGE = new InjectionToken<(url: string) => void>(
  'OPEN_PAGE',
  {
    providedIn: 'root',
    factory: () => {
      const location = inject(DOCUMENT).location;
      return (url: string) => location.assign(url);
    },
  },
);
