import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { GET_MEMBER_LLM_ACCESS_RESPONSE } from './schemas/get-member-llm-access.schema';
import { UPDATE_MEMBER_LLM_ACCESS_REQUEST } from './schemas/update-member-llm-access.schema';

describe('MemberLlmAccess contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'MemberLlmAccess', {
        GetMemberLlmAccess: { response: GET_MEMBER_LLM_ACCESS_RESPONSE },
        UpdateMemberLlmAccess: { request: UPDATE_MEMBER_LLM_ACCESS_REQUEST },
      }),
    ).toEqual([]);
  });
});
