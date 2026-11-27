import { Component, computed } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { SessionFacade } from '#kb-agent/auth/data-access/account';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';

/**
 * The menu of the signed-in user in the top bar: an avatar with their initial, their email address and sign-out.
 */
@Component({
  imports: [
    MatIcon,
    MatIconButton,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    TranslatePipe,
  ],
  selector: 'kb-user-menu',
  styleUrl: './user-menu.component.scss',
  templateUrl: './user-menu.component.html',
})
export class UserMenuComponent {
  protected readonly session = this._sessionFacade.session;
  protected readonly initial = computed(() => this._initial());

  constructor(
    private readonly _sessionFacade: SessionFacade,
    private readonly _router: Router,
  ) {}

  protected async logout(): Promise<void> {
    await this._sessionFacade.logout().then(
      () => this._router.navigateByUrl(ACCOUNT_PATHS.login),
      () => undefined,
    );
  }

  private _initial(): string {
    return (
      this._sessionFacade.session()?.email.charAt(0).toLocaleUpperCase() ?? ''
    );
  }
}
