import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import { ChangeMemberRoleRequest } from './schemas/change-member-role.schema';
import {
  MemberSort,
  SEARCH_MEMBERS_RESPONSE,
  SearchMembersRequest,
  SearchMembersResponse,
} from './schemas/search-members.schema';
import { TransferOwnershipRequest } from './schemas/transfer-ownership.schema';

const MEMBERS_ROUTE_GROUP = '/admin/members';

/**
 * The page and the sort order of a search, sent in the query string.
 */
export interface MembersPage {
  offset: number;
  limit: number;
  sort: MemberSort;
}

/**
 * Calls the endpoints of the backend members route group.
 */
@Injectable({ providedIn: 'root' })
export class MembersApiService extends BackendHttpService {
  constructor() {
    super(MEMBERS_ROUTE_GROUP);
  }

  /**
   * Searches the members of the current tenant.
   *
   * @param request The filters of the search.
   * @param page The page and the sort order.
   * @returns One page of the members found, with their total number.
   */
  public searchMembers(
    request: SearchMembersRequest,
    page: MembersPage,
  ): Promise<SearchMembersResponse> {
    return this.post('/search', request, SEARCH_MEMBERS_RESPONSE, { ...page });
  }

  /**
   * Changes the role of a member.
   *
   * @param id The identifier of the membership.
   * @param request The new role.
   * @returns Resolves when the role is changed.
   */
  public changeMemberRole(
    id: string,
    request: ChangeMemberRoleRequest,
  ): Promise<void> {
    return this.put(`/${id}`, request, NO_CONTENT);
  }

  /**
   * Removes a member from the current tenant, with their grants on its collections.
   *
   * @param id The identifier of the membership.
   * @returns Resolves when the member is removed.
   */
  public removeMember(id: string): Promise<void> {
    return this.delete(`/${id}`, NO_CONTENT);
  }

  /**
   * Transfers the ownership of the current tenant to a member; the caller becomes an administrator.
   *
   * @param id The identifier of the membership of the new owner.
   * @param request The current password of the caller.
   * @returns Resolves when the ownership is transferred.
   */
  public transferOwnership(
    id: string,
    request: TransferOwnershipRequest,
  ): Promise<void> {
    return this.post(`/${id}/transfer-ownership`, request, NO_CONTENT);
  }
}
