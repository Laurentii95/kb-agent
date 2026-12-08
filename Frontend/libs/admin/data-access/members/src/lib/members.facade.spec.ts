import { TestBed } from '@angular/core/testing';
import { MembersApiService } from './members-api.service';
import { DEFAULT_MEMBERS_QUERY, Member, MembersFacade } from './members.facade';

const MEMBER: Member = {
  id: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a',
  email: 'anna@example.com',
  role: 'Member',
  joinedAt: '2026-12-08T10:00:00+00:00',
  canChangeRole: true,
  canRemove: true,
  canTransferOwnership: true,
  canChangeLlmAccess: true,
};

type MembersApi = Pick<
  MembersApiService,
  'searchMembers' | 'changeMemberRole' | 'removeMember' | 'transferOwnership'
>;

function fakeApi(members: Member[]) {
  return {
    searchMembers: vi.fn<MembersApi['searchMembers']>((_request, page) =>
      Promise.resolve({
        items: members,
        totalCount: members.length,
        offset: page.offset,
        limit: page.limit,
      }),
    ),
    changeMemberRole: vi.fn<MembersApi['changeMemberRole']>(() =>
      Promise.resolve(),
    ),
    removeMember: vi.fn<MembersApi['removeMember']>(() => Promise.resolve()),
    transferOwnership: vi.fn<MembersApi['transferOwnership']>(() =>
      Promise.resolve(),
    ),
  } satisfies MembersApi;
}

function createFacade(api: MembersApi): MembersFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: MembersApiService, useValue: api }],
  });
  return TestBed.inject(MembersFacade);
}

describe('MembersFacade', () => {
  it('loads the page of a search, sending only the filters that are set', async () => {
    const api = fakeApi([MEMBER]);
    const facade = createFacade(api);

    await facade.search({ ...DEFAULT_MEMBERS_QUERY, search: '  anna ' });

    expect(api.searchMembers).toHaveBeenCalledWith(
      { search: 'anna', role: null },
      { offset: 0, limit: 20, sort: 'JoinedAtDesc' },
    );
    expect(facade.members()).toEqual([MEMBER]);
    expect(facade.totalCount()).toBe(1);
    expect(facade.loading()).toBe(false);
  });

  it('filters by the chosen roles', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await facade.search({ ...DEFAULT_MEMBERS_QUERY, roles: ['Admin'] });

    expect(api.searchMembers).toHaveBeenCalledWith(
      { search: null, role: ['Admin'] },
      { offset: 0, limit: 20, sort: 'JoinedAtDesc' },
    );
  });

  it('changes the role of a member and reloads the page', async () => {
    const api = fakeApi([MEMBER]);
    const facade = createFacade(api);

    await facade.changeRole(MEMBER, 'Admin');

    expect(api.changeMemberRole).toHaveBeenCalledWith(MEMBER.id, {
      role: 'Admin',
    });
    expect(api.searchMembers).toHaveBeenCalledTimes(1);
  });

  it('removes a member and reloads the page', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await facade.remove(MEMBER);

    expect(api.removeMember).toHaveBeenCalledWith(MEMBER.id);
    expect(api.searchMembers).toHaveBeenCalledTimes(1);
  });

  it('transfers the ownership with the password and reloads the page', async () => {
    const api = fakeApi([MEMBER]);
    const facade = createFacade(api);

    await facade.transferOwnership(MEMBER, 'secret');

    expect(api.transferOwnership).toHaveBeenCalledWith(MEMBER.id, {
      password: 'secret',
    });
    expect(api.searchMembers).toHaveBeenCalledTimes(1);
  });

  it('does not reload when the backend refuses a removal', async () => {
    const api = fakeApi([MEMBER]);
    api.removeMember.mockRejectedValue(new Error('conflict'));
    const facade = createFacade(api);

    await expect(facade.remove(MEMBER)).rejects.toThrow('conflict');
    expect(api.searchMembers).not.toHaveBeenCalled();
  });
});
