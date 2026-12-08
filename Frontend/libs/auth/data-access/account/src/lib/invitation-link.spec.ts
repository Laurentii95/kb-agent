import { readInvitationLink } from './invitation-link';

const TENANT_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d';
const INVITATION_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3e';

describe('readInvitationLink', () => {
  it('reads the tenant, the invitation and the token', () => {
    expect(
      readInvitationLink(
        `tenantId=${TENANT_ID}&invitationId=${INVITATION_ID}&token=Ab-_9x`,
      ),
    ).toEqual({
      tenantId: TENANT_ID,
      invitationId: INVITATION_ID,
      token: 'Ab-_9x',
    });
  });

  it.each([
    null,
    '',
    `tenantId=${TENANT_ID}&invitationId=${INVITATION_ID}`,
    `tenantId=not-a-uuid&invitationId=${INVITATION_ID}&token=abc`,
  ])(
    'returns null when the fragment is not a complete link (%s)',
    (fragment) => {
      expect(readInvitationLink(fragment)).toBeNull();
    },
  );
});
