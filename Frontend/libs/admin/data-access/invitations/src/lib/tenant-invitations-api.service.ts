import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import {
  CREATE_INVITATION_RESPONSE,
  CreateInvitationRequest,
  CreateInvitationResponse,
} from './schemas/create-invitation.schema';
import {
  InvitationSort,
  SEARCH_INVITATIONS_RESPONSE,
  SearchInvitationsRequest,
  SearchInvitationsResponse,
} from './schemas/search-invitations.schema';

const TENANT_INVITATIONS_ROUTE_GROUP = '/admin/invitations';

/**
 * The page and the sort order of a search, sent in the query string.
 */
export interface InvitationsPage {
  offset: number;
  limit: number;
  sort: InvitationSort;
}

/**
 * Calls the endpoints of the backend tenant invitations route group.
 */
@Injectable({ providedIn: 'root' })
export class TenantInvitationsApiService extends BackendHttpService {
  constructor() {
    super(TENANT_INVITATIONS_ROUTE_GROUP);
  }

  /**
   * Searches the invitations to join the current tenant.
   *
   * @param request The filters of the search.
   * @param page The page and the sort order.
   * @returns One page of the invitations found, with their total number.
   */
  public searchInvitations(
    request: SearchInvitationsRequest,
    page: InvitationsPage,
  ): Promise<SearchInvitationsResponse> {
    return this.post('/search', request, SEARCH_INVITATIONS_RESPONSE, {
      ...page,
    });
  }

  /**
   * Invites an email address to join the current tenant; the backend emails the invitation link.
   *
   * @param request The address and the role.
   * @returns The created invitation.
   */
  public createInvitation(
    request: CreateInvitationRequest,
  ): Promise<CreateInvitationResponse> {
    return this.post('', request, CREATE_INVITATION_RESPONSE);
  }

  /**
   * Revokes a pending invitation, so its link stops working.
   *
   * @param id The identifier of the invitation.
   * @returns Resolves when the invitation is revoked.
   */
  public revokeInvitation(id: string): Promise<void> {
    return this.post(`/${id}/revoke`, {}, NO_CONTENT);
  }
}
