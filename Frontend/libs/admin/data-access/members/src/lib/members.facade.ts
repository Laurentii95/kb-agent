import { Injectable, Signal, signal } from '@angular/core';
import { MembersApiService } from './members-api.service';
import { MemberResponse, TenantRole } from './schemas/member.schema';
import { MemberSort } from './schemas/search-members.schema';

/**
 * A member of the current tenant, with what the user can do on it.
 */
export type Member = MemberResponse;

/**
 * The search the list of members shows: a text the addresses contain, the roles, the page and the sort order.
 */
export interface MembersQuery {
  search: string;
  roles: readonly TenantRole[];
  offset: number;
  limit: number;
  sort: MemberSort;
}

/**
 * The search shown before the user changes it: every member, newest first, first page.
 */
export const DEFAULT_MEMBERS_QUERY: MembersQuery = {
  search: '',
  roles: [],
  offset: 0,
  limit: 20,
  sort: 'JoinedAtDesc',
};

/**
 * The members of the current tenant: the page of the current search, changes of role, removals and the transfer of
 * the ownership.
 */
@Injectable({ providedIn: 'root' })
export class MembersFacade {
  /**
   * The members of the current page.
   */
  public readonly members: Signal<readonly Member[]>;

  /**
   * The number of members found by the current search, on every page.
   */
  public readonly totalCount: Signal<number>;

  /**
   * The current search.
   */
  public readonly query: Signal<MembersQuery>;

  /**
   * Whether a page is being loaded.
   */
  public readonly loading: Signal<boolean>;

  private readonly _members = signal<readonly Member[]>([]);
  private readonly _totalCount = signal(0);
  private readonly _query = signal<MembersQuery>(DEFAULT_MEMBERS_QUERY);
  private readonly _loading = signal(false);

  constructor(private readonly _membersApiService: MembersApiService) {
    this.members = this._members.asReadonly();
    this.totalCount = this._totalCount.asReadonly();
    this.query = this._query.asReadonly();
    this.loading = this._loading.asReadonly();
  }

  /**
   * Loads the page of a search.
   *
   * @param query The search, its page and its sort order.
   * @returns Resolves when the page is loaded.
   */
  public async search(query: MembersQuery): Promise<void> {
    this._query.set(query);
    await this._load();
  }

  /**
   * Changes the role of a member, then reloads the current page.
   *
   * @param member The member.
   * @param role The new role.
   * @returns Resolves when the role is changed; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async changeRole(member: Member, role: TenantRole): Promise<void> {
    await this._membersApiService.changeMemberRole(member.id, { role });
    await this._load();
  }

  /**
   * Removes a member from the current tenant, then reloads the current page.
   *
   * @param member The member to remove.
   * @returns Resolves when the member is removed; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async remove(member: Member): Promise<void> {
    await this._membersApiService.removeMember(member.id);
    await this._load();
  }

  /**
   * Makes a member the owner of the current tenant, then reloads the current page, where the user is now an
   * administrator.
   *
   * @param member The new owner.
   * @param password The current password of the user.
   * @returns Resolves when the ownership is transferred; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async transferOwnership(
    member: Member,
    password: string,
  ): Promise<void> {
    await this._membersApiService.transferOwnership(member.id, { password });
    await this._load();
  }

  private async _load(): Promise<void> {
    this._loading.set(true);
    try {
      const { search, roles, ...page } = this._query();
      const trimmed = search.trim();
      const result = await this._membersApiService.searchMembers(
        {
          search: trimmed === '' ? null : trimmed,
          role: roles.length === 0 ? null : [...roles],
        },
        page,
      );
      this._members.set(result.items);
      this._totalCount.set(result.totalCount);
    } finally {
      this._loading.set(false);
    }
  }
}
