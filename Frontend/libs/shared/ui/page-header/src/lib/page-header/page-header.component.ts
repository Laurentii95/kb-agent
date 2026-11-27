import { Component, input } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { filter, map } from 'rxjs';
import { Breadcrumb, breadcrumbsOf } from '../breadcrumbs';

/**
 * The header of a page: its breadcrumbs, its title and, through content projection, its actions.
 */
@Component({
  imports: [RouterLink, TranslatePipe],
  selector: 'kb-page-header',
  styleUrl: './page-header.component.scss',
  templateUrl: './page-header.component.html',
})
export class PageHeaderComponent {
  /**
   * The title of the page, already translated.
   */
  public readonly heading = input.required<string>();

  protected readonly breadcrumbs;

  constructor(private readonly _router: Router) {
    this.breadcrumbs = toSignal(
      this._router.events.pipe(
        filter((event) => event instanceof NavigationEnd),
        map(() => this._currentBreadcrumbs()),
      ),
      { initialValue: this._currentBreadcrumbs() },
    );
  }

  private _currentBreadcrumbs(): Breadcrumb[] {
    return breadcrumbsOf(this._router.routerState.snapshot.root);
  }
}
