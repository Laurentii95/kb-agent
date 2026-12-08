import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { ACCEPT_INVITATION_REQUEST } from './schemas/accept-invitation.schema';
import {
  INSPECT_INVITATION_REQUEST,
  INSPECT_INVITATION_RESPONSE,
} from './schemas/inspect-invitation.schema';

describe('Invitations contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Invitations', {
        InspectInvitation: {
          request: INSPECT_INVITATION_REQUEST,
          response: INSPECT_INVITATION_RESPONSE,
        },
        AcceptInvitation: { request: ACCEPT_INVITATION_REQUEST },
      }),
    ).toEqual([]);
  });
});
