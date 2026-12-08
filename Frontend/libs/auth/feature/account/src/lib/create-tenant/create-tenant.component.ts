import { Location } from '@angular/common';
import { Component, Inject } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { TranslatePipe } from '@ngx-translate/core';
import { ACCOUNT_PATHS } from '#kb-agent/auth/feature/account/routing';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { CreateTenantFormComponent } from '../create-tenant-form/create-tenant-form.component';
import { OPEN_PAGE } from '../tenant-switcher/open-page';

/**
 * The page that creates another workspace owned by the user, then opens the app again on its home page, in the new
 * workspace.
 */
@Component({
  imports: [
    CreateTenantFormComponent,
    MatCard,
    MatCardContent,
    PageHeaderComponent,
    TranslatePipe,
  ],
  selector: 'kb-create-tenant',
  styleUrl: './create-tenant.component.scss',
  templateUrl: './create-tenant.component.html',
})
export class CreateTenantComponent {
  constructor(
    private readonly _location: Location,
    @Inject(OPEN_PAGE) private readonly _openPage: (url: string) => void,
  ) {}

  protected openHome(): void {
    this._openPage(this._location.prepareExternalUrl(ACCOUNT_PATHS.home));
  }
}
