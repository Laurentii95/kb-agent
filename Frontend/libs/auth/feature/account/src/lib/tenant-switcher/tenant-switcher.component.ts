import { BreakpointObserver, Breakpoints } from '@angular/cdk/layout';
import { Location } from '@angular/common';
import { Component, Inject, input, Signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatDivider } from '@angular/material/divider';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { map } from 'rxjs';
import {
  SessionFacade,
  UserTenantsFacade,
} from '#kb-agent/auth/data-access/account';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { OPEN_PAGE } from './open-page';

/**
 * The workspace switcher in the top bar: the current workspace, and a menu of the workspaces of the user that switches
 * the session to another one and opens the app again on its home page; in the app that creates workspaces, the menu
 * also opens the page that creates one.
 */
@Component({
  imports: [
    MatButton,
    MatDivider,
    MatIcon,
    MatIconButton,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    RouterLink,
    TranslatePipe,
  ],
  selector: 'kb-tenant-switcher',
  styleUrl: './tenant-switcher.component.scss',
  templateUrl: './tenant-switcher.component.html',
})
export class TenantSwitcherComponent {
  /**
   * Whether the menu offers to create another workspace.
   */
  public readonly canCreateTenant = input(false);

  protected readonly createTenantPath = ACCOUNT_PATHS.createTenant;
  protected readonly session = this._sessionFacade.session;
  protected readonly tenants = this._userTenantsFacade.tenants;
  protected readonly handset: Signal<boolean>;

  constructor(
    private readonly _sessionFacade: SessionFacade,
    private readonly _userTenantsFacade: UserTenantsFacade,
    private readonly _breakpointObserver: BreakpointObserver,
    private readonly _location: Location,
    @Inject(OPEN_PAGE) private readonly _openPage: (url: string) => void,
  ) {
    this.handset = toSignal(
      this._breakpointObserver
        .observe(Breakpoints.Handset)
        .pipe(map((state) => state.matches)),
      { initialValue: false },
    );
  }

  protected async loadTenants(): Promise<void> {
    await this._userTenantsFacade.load().catch(() => undefined);
  }

  protected async switchTo(tenantId: string): Promise<void> {
    await this._sessionFacade.switchTenant(tenantId).then(
      () => this._openHome(),
      () => undefined,
    );
  }

  private _openHome(): void {
    this._openPage(this._location.prepareExternalUrl(ACCOUNT_PATHS.home));
  }
}
