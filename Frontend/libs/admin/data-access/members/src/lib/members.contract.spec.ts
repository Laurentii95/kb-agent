import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { CHANGE_MEMBER_ROLE_REQUEST } from './schemas/change-member-role.schema';
import {
  SEARCH_MEMBERS_REQUEST,
  SEARCH_MEMBERS_RESPONSE,
} from './schemas/search-members.schema';
import { TRANSFER_OWNERSHIP_REQUEST } from './schemas/transfer-ownership.schema';

describe('Members contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Members', {
        SearchMembers: {
          request: SEARCH_MEMBERS_REQUEST,
          response: SEARCH_MEMBERS_RESPONSE,
        },
        ChangeMemberRole: { request: CHANGE_MEMBER_ROLE_REQUEST },
        RemoveMember: {},
        TransferOwnership: { request: TRANSFER_OWNERSHIP_REQUEST },
      }),
    ).toEqual([]);
  });
});
