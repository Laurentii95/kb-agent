import { Injectable } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { InvitationLink } from './invitation-link';
import { InvitationsApiService } from './invitations-api.service';
import { toApiLanguage } from './languages';
import { InspectInvitationResponse } from './schemas/inspect-invitation.schema';

/**
 * A pending invitation as the invited user sees it before accepting it.
 */
export type InvitationPreview = InspectInvitationResponse;

/**
 * The steps of an invited user, taken without a session: reading the invitation and accepting it.
 */
@Injectable({ providedIn: 'root' })
export class InvitationAcceptanceFacade {
  constructor(
    private readonly _invitationsApiService: InvitationsApiService,
    private readonly _translateService: TranslateService,
  ) {}

  /**
   * Reads the pending invitation of a link.
   *
   * @param link The values of the invitation link.
   * @returns The invitation; rejects with an `ApiProblemError` when the link is not valid.
   */
  public inspect(link: InvitationLink): Promise<InvitationPreview> {
    return this._invitationsApiService.inspectInvitation(link.invitationId, {
      tenantId: link.tenantId,
      token: link.token,
    });
  }

  /**
   * Accepts the invitation of a link; a new account gets the password and the current language of the UI.
   *
   * @param link The values of the invitation link.
   * @param password The password of the new account, or `null` when the address already has an account.
   * @returns Resolves when the user joined the tenant; rejects with an `ApiProblemError` carrying the invalid fields.
   */
  public accept(link: InvitationLink, password: string | null): Promise<void> {
    return this._invitationsApiService.acceptInvitation(link.invitationId, {
      tenantId: link.tenantId,
      token: link.token,
      password,
      language: toApiLanguage(this._translateService.getCurrentLang()),
    });
  }
}
