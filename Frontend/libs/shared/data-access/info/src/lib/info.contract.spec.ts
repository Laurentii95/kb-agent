import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { GET_INFO_RESPONSE } from './schemas/get-info.schema';

describe('Info contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Info', {
        GetInfo: { response: GET_INFO_RESPONSE },
      }),
    ).toEqual([]);
  });
});
