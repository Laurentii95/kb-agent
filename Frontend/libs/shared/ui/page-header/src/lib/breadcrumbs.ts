import { ActivatedRouteSnapshot } from '@angular/router';
import * as z from 'zod';

const BREADCRUMB_KEY = 'breadcrumb';
const BREADCRUMB_LABEL = z.string().optional();
const PATH_SEPARATOR = '/';

/**
 * A step of the path from the home page to the current page.
 */
export interface Breadcrumb {
  /**
   * The translation key of the label.
   */
  readonly label: string;

  /**
   * The absolute URL of the step.
   */
  readonly url: string;
}

/**
 * Lists the breadcrumbs of the current page from the `breadcrumb` data of the routes it went through.
 *
 * @param root The root of the router state.
 * @returns The breadcrumbs, from the outermost route to the current one.
 */
export function breadcrumbsOf(root: ActivatedRouteSnapshot): Breadcrumb[] {
  const breadcrumbs: Breadcrumb[] = [];
  const segments: string[] = [];
  for (let route = root.firstChild; route !== null; route = route.firstChild) {
    segments.push(...route.url.map((segment) => segment.path));
    const label = BREADCRUMB_LABEL.parse(
      route.routeConfig?.data?.[BREADCRUMB_KEY],
    );
    if (label !== undefined) {
      breadcrumbs.push({
        label,
        url: PATH_SEPARATOR + segments.join(PATH_SEPARATOR),
      });
    }
  }
  return breadcrumbs;
}
