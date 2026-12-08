import { Injectable } from '@angular/core';
import {
  BackendHttpService,
  NO_CONTENT,
} from '#kb-agent/shared/data-access/http';
import { AcceptInvitationRequest } from './schemas/accept-invitation.schema';
import {
  INSPECT_INVITATION_RESPONSE,
  InspectInvitationRequest,
  InspectInvitationResponse,
} from './schemas/inspect-invitation.schema';

const INVITATIONS_ROUTE_GROUP = '/invitations';

/**
 * Calls the endpoints of the backend invitations route group, used without a session by the invited users.
 */
@Injectable({ providedIn: 'root' })
export class InvitationsApiService extends BackendHttpService {
  constructor() {
    super(INVITATIONS_ROUTE_GROUP);
  }

  /**
   * Reads a pending invitation through the values of its link.
   *
   * @param id The identifier of the invitation.
   * @param request The inviting tenant and the token of the link.
   * @returns The inviting tenant, the invited address and role, and whether the address already has an account.
   */
  public inspectInvitation(
    id: string,
    request: InspectInvitationRequest,
  ): Promise<InspectInvitationResponse> {
    return this.post(`/${id}/inspect`, request, INSPECT_INVITATION_RESPONSE);
  }

  /**
   * Accepts a pending invitation, creating the account of the invited address when it has none.
   *
   * @param id The identifier of the invitation.
   * @param request The values of the link, the password of a new account and its language.
   * @returns Resolves when the invited user is a member of the tenant.
   */
  public acceptInvitation(
    id: string,
    request: AcceptInvitationRequest,
  ): Promise<void> {
    return this.post(`/${id}/accept`, request, NO_CONTENT);
  }
}
