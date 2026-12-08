import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import {
  CREATE_INVITATION_REQUEST,
  CREATE_INVITATION_RESPONSE,
} from './schemas/create-invitation.schema';
import {
  SEARCH_INVITATIONS_REQUEST,
  SEARCH_INVITATIONS_RESPONSE,
} from './schemas/search-invitations.schema';

describe('TenantInvitations contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'TenantInvitations', {
        SearchInvitations: {
          request: SEARCH_INVITATIONS_REQUEST,
          response: SEARCH_INVITATIONS_RESPONSE,
        },
        CreateInvitation: {
          request: CREATE_INVITATION_REQUEST,
          response: CREATE_INVITATION_RESPONSE,
        },
        RevokeInvitation: {},
      }),
    ).toEqual([]);
  });
});
