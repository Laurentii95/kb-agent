import { Injectable, Signal, signal } from '@angular/core';
import { CreateInvitationRequest } from './schemas/create-invitation.schema';
import {
  InvitationResponse,
  InvitationStatus,
} from './schemas/invitation.schema';
import { InvitationSort } from './schemas/search-invitations.schema';
import { TenantInvitationsApiService } from './tenant-invitations-api.service';

/**
 * An invitation to join the current tenant, with its state.
 */
export type Invitation = InvitationResponse;

/**
 * The address to invite and the role the invited user receives.
 */
export type NewInvitation = CreateInvitationRequest;

/**
 * The search the list of invitations shows: a text the addresses contain, the states, the page and the sort order.
 */
export interface InvitationsQuery {
  search: string;
  statuses: readonly InvitationStatus[];
  offset: number;
  limit: number;
  sort: InvitationSort;
}

/**
 * The search shown before the user changes it: every invitation, newest first, first page.
 */
export const DEFAULT_INVITATIONS_QUERY: InvitationsQuery = {
  search: '',
  statuses: [],
  offset: 0,
  limit: 20,
  sort: 'CreatedAtDesc',
};

/**
 * The invitations to join the current tenant: the page of the current search, new invitations and their revocation.
 */
@Injectable({ providedIn: 'root' })
export class InvitationsFacade {
  /**
   * The invitations of the current page.
   */
  public readonly invitations: Signal<readonly Invitation[]>;

  /**
   * The number of invitations found by the current search, on every page.
   */
  public readonly totalCount: Signal<number>;

  /**
   * The current search.
   */
  public readonly query: Signal<InvitationsQuery>;

  /**
   * Whether a page is being loaded.
   */
  public readonly loading: Signal<boolean>;

  private readonly _invitations = signal<readonly Invitation[]>([]);
  private readonly _totalCount = signal(0);
  private readonly _query = signal<InvitationsQuery>(DEFAULT_INVITATIONS_QUERY);
  private readonly _loading = signal(false);

  constructor(
    private readonly _tenantInvitationsApiService: TenantInvitationsApiService,
  ) {
    this.invitations = this._invitations.asReadonly();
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
  public async search(query: InvitationsQuery): Promise<void> {
    this._query.set(query);
    await this._load();
  }

  /**
   * Invites an address to join the current tenant, then reloads the current page.
   *
   * @param invitation The address and the role.
   * @returns The created invitation; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async invite(invitation: NewInvitation): Promise<Invitation> {
    const created =
      await this._tenantInvitationsApiService.createInvitation(invitation);
    await this._load();
    return created;
  }

  /**
   * Revokes a pending invitation, then reloads the current page.
   *
   * @param invitation The invitation to revoke.
   * @returns Resolves when the invitation is revoked; rejects with an `ApiProblemError` when the backend refuses it.
   */
  public async revoke(invitation: Invitation): Promise<void> {
    await this._tenantInvitationsApiService.revokeInvitation(invitation.id);
    await this._load();
  }

  private async _load(): Promise<void> {
    this._loading.set(true);
    try {
      const { search, statuses, ...page } = this._query();
      const trimmed = search.trim();
      const result = await this._tenantInvitationsApiService.searchInvitations(
        {
          search: trimmed === '' ? null : trimmed,
          status: statuses.length === 0 ? null : [...statuses],
        },
        page,
      );
      this._invitations.set(result.items);
      this._totalCount.set(result.totalCount);
    } finally {
      this._loading.set(false);
    }
  }
}
