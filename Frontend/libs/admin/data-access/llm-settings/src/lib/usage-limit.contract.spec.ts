import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { GET_USAGE_LIMIT_RESPONSE } from './schemas/get-usage-limit.schema';
import { UPDATE_USAGE_LIMIT_REQUEST } from './schemas/update-usage-limit.schema';

describe('UsageLimit contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'UsageLimit', {
        GetUsageLimit: { response: GET_USAGE_LIMIT_RESPONSE },
        UpdateUsageLimit: { request: UPDATE_USAGE_LIMIT_REQUEST },
      }),
    ).toEqual([]);
  });
});
