import { TestBed } from '@angular/core/testing';
import {
  DEFAULT_INVITATIONS_QUERY,
  Invitation,
  InvitationsFacade,
} from './invitations.facade';
import { TenantInvitationsApiService } from './tenant-invitations-api.service';

const PENDING: Invitation = {
  id: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a',
  email: 'anna@example.com',
  role: 'Member',
  status: 'Pending',
  createdAt: '2026-12-08T10:00:00+00:00',
  expiresAt: '2026-12-15T10:00:00+00:00',
};

type TenantInvitationsApi = Pick<
  TenantInvitationsApiService,
  'searchInvitations' | 'createInvitation' | 'revokeInvitation'
>;

function fakeApi(invitations: Invitation[]) {
  return {
    searchInvitations: vi.fn<TenantInvitationsApi['searchInvitations']>(
      (_request, page) =>
        Promise.resolve({
          items: invitations,
          totalCount: invitations.length,
          offset: page.offset,
          limit: page.limit,
        }),
    ),
    createInvitation: vi.fn<TenantInvitationsApi['createInvitation']>(() =>
      Promise.resolve(PENDING),
    ),
    revokeInvitation: vi.fn<TenantInvitationsApi['revokeInvitation']>(() =>
      Promise.resolve(),
    ),
  } satisfies TenantInvitationsApi;
}

function createFacade(api: TenantInvitationsApi): InvitationsFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: TenantInvitationsApiService, useValue: api }],
  });
  return TestBed.inject(InvitationsFacade);
}

describe('InvitationsFacade', () => {
  it('loads the page of a search, sending only the filters that are set', async () => {
    const api = fakeApi([PENDING]);
    const facade = createFacade(api);

    await facade.search({ ...DEFAULT_INVITATIONS_QUERY, search: '  anna ' });

    expect(api.searchInvitations).toHaveBeenCalledWith(
      { search: 'anna', status: null },
      { offset: 0, limit: 20, sort: 'CreatedAtDesc' },
    );
    expect(facade.invitations()).toEqual([PENDING]);
    expect(facade.totalCount()).toBe(1);
    expect(facade.loading()).toBe(false);
  });

  it('filters by the chosen states', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await facade.search({
      ...DEFAULT_INVITATIONS_QUERY,
      statuses: ['Revoked', 'Expired'],
    });

    expect(api.searchInvitations).toHaveBeenCalledWith(
      { search: null, status: ['Revoked', 'Expired'] },
      expect.objectContaining({ offset: 0 }),
    );
  });

  it('invites an address and reloads the current page', async () => {
    const api = fakeApi([PENDING]);
    const facade = createFacade(api);

    const created = await facade.invite({
      email: 'anna@example.com',
      role: 'Member',
    });

    expect(created).toEqual(PENDING);
    expect(api.createInvitation).toHaveBeenCalledWith({
      email: 'anna@example.com',
      role: 'Member',
    });
    expect(api.searchInvitations).toHaveBeenCalledTimes(1);
  });

  it('revokes an invitation and reloads the current page', async () => {
    const api = fakeApi([PENDING]);
    const facade = createFacade(api);

    await facade.revoke(PENDING);

    expect(api.revokeInvitation).toHaveBeenCalledWith(PENDING.id);
    expect(api.searchInvitations).toHaveBeenCalledTimes(1);
  });

  it('does not reload when the invitation is refused', async () => {
    const api = fakeApi([]);
    api.createInvitation.mockRejectedValueOnce(new Error('conflict'));
    const facade = createFacade(api);

    await expect(
      facade.invite({ email: 'anna@example.com', role: 'Member' }),
    ).rejects.toThrow('conflict');

    expect(api.searchInvitations).not.toHaveBeenCalled();
  });
});
