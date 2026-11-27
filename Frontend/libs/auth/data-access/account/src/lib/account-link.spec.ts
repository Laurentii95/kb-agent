import { readAccountLink } from './account-link';

const USER_ID = '0193a7c2-5e1f-7a3b-9c4d-2e6f8a0b1c3d';

describe('readAccountLink', () => {
  it('keeps the characters of a base64 token as the router decoded them', () => {
    expect(readAccountLink(`userId=${USER_ID}&token=CfDJ8+Ol/F9x==`)).toEqual({
      userId: USER_ID,
      token: 'CfDJ8+Ol/F9x==',
    });
  });

  it.each([null, '', `userId=${USER_ID}`, 'userId=not-a-uuid&token=abc'])(
    'returns null when the fragment is not a complete link (%s)',
    (fragment) => {
      expect(readAccountLink(fragment)).toBeNull();
    },
  );
});
