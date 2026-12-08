import { Injectable, Signal, signal } from '@angular/core';
import { AccountApiService, UserTenantsPage } from './account-api.service';
import { UserTenantResponse } from './schemas/search-user-tenants.schema';

const MAX_PAGE_LIMIT = 200;

const TENANTS_PAGE: UserTenantsPage = {
  offset: 0,
  limit: MAX_PAGE_LIMIT,
  sort: 'NameAsc',
};

/**
 * A workspace the signed-in user is a member of, with their role there.
 */
export type UserTenant = UserTenantResponse;

/**
 * The workspaces of the signed-in user, the ones the session can switch to.
 */
@Injectable({ providedIn: 'root' })
export class UserTenantsFacade {
  /**
   * The workspaces of the user, sorted by name; empty before they are loaded.
   */
  public readonly tenants: Signal<readonly UserTenant[]>;

  private readonly _tenants = signal<readonly UserTenant[]>([]);

  constructor(private readonly _accountApiService: AccountApiService) {
    this.tenants = this._tenants.asReadonly();
  }

  /**
   * Reads the workspaces of the user, the first ones by name up to the largest page.
   *
   * @returns Resolves when the workspaces are known.
   */
  public async load(): Promise<void> {
    const page = await this._accountApiService.searchUserTenants(
      { search: null },
      TENANTS_PAGE,
    );
    this._tenants.set(page.items);
  }
}
