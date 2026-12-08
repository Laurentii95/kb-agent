import { TestBed } from '@angular/core/testing';
import { MemberLlmAccessApiService } from './member-llm-access-api.service';
import {
  MemberLlmAccess,
  MemberLlmAccessChange,
  MemberLlmAccessFacade,
} from './member-llm-access.facade';

const ID = '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a';

const ACCESS: MemberLlmAccess = {
  membershipId: ID,
  allModels: true,
  providers: [],
  categories: [],
  modelIds: [],
  monthlyLimitUsd: null,
  month: '2026-12-01',
  spentUsd: 0,
  models: [],
};

type MemberLlmAccessApi = Pick<
  MemberLlmAccessApiService,
  'getMemberLlmAccess' | 'updateMemberLlmAccess'
>;

function fakeApi() {
  return {
    getMemberLlmAccess: vi.fn<MemberLlmAccessApi['getMemberLlmAccess']>(() =>
      Promise.resolve(ACCESS),
    ),
    updateMemberLlmAccess: vi.fn(() => Promise.resolve()),
  } satisfies MemberLlmAccessApi;
}

function createFacade(api: MemberLlmAccessApi): MemberLlmAccessFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: MemberLlmAccessApiService, useValue: api }],
  });
  return TestBed.inject(MemberLlmAccessFacade);
}

describe('MemberLlmAccessFacade', () => {
  it('has no access before loading', () => {
    const facade = createFacade(fakeApi());

    expect(facade.access()).toBeNull();
  });

  it('loads the access of a member', async () => {
    const api = fakeApi();
    const facade = createFacade(api);

    await facade.load(ID);

    expect(api.getMemberLlmAccess).toHaveBeenCalledWith(ID);
    expect(facade.access()).toEqual(ACCESS);
  });

  it('saves the access of a member', async () => {
    const api = fakeApi();
    const facade = createFacade(api);
    const change: MemberLlmAccessChange = {
      allModels: false,
      providers: ['Anthropic'],
      categories: [],
      modelIds: [],
      monthlyLimitUsd: 10,
    };

    await facade.save(ID, change);

    expect(api.updateMemberLlmAccess).toHaveBeenCalledWith(ID, change);
  });
});
