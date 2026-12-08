import { Component, OnInit, signal } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { Router } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  SessionFacade,
  UserTenantsFacade,
} from '#kb-agent/auth/data-access/account';
import { AuthCardComponent } from '#kb-agent/auth/ui/card';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { CreateTenantFormComponent } from '../create-tenant-form/create-tenant-form.component';

/**
 * The page of a signed-in user who belongs to no workspace: they create one, wait for an invitation or sign out; a
 * workspace joined in the meantime is opened at once.
 */
@Component({
  imports: [
    AuthCardComponent,
    CreateTenantFormComponent,
    MatButton,
    MatIcon,
    TranslatePipe,
  ],
  selector: 'kb-no-tenant',
  styleUrl: './no-tenant.component.scss',
  templateUrl: './no-tenant.component.html',
})
export class NoTenantComponent implements OnInit {
  protected readonly failures = signal(0);

  constructor(
    private readonly _sessionFacade: SessionFacade,
    private readonly _userTenantsFacade: UserTenantsFacade,
    private readonly _router: Router,
  ) {}

  public async ngOnInit(): Promise<void> {
    await this._userTenantsFacade.load().catch(() => undefined);
    const [joined] = this._userTenantsFacade.tenants();
    if (joined !== undefined) {
      await this._sessionFacade.switchTenant(joined.tenantId).then(
        () => this._openHome(),
        () => undefined,
      );
    }
  }

  protected async openHome(): Promise<void> {
    await this._openHome();
  }

  protected countFailure(): void {
    this.failures.update((failures) => failures + 1);
  }

  protected async logout(): Promise<void> {
    await this._sessionFacade.logout().then(
      () => this._router.navigateByUrl(ACCOUNT_PATHS.login),
      () => undefined,
    );
  }

  private async _openHome(): Promise<void> {
    await this._router.navigateByUrl(ACCOUNT_PATHS.home);
  }
}
