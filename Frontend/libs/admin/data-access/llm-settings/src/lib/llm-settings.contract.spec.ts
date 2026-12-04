import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { GET_LLM_SETTINGS_RESPONSE } from './schemas/get-llm-settings.schema';
import { SET_LLM_PROVIDER_KEY_REQUEST } from './schemas/set-llm-provider-key.schema';
import { UPDATE_LLM_SETTINGS_REQUEST } from './schemas/update-llm-settings.schema';

describe('LlmSettings contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'LlmSettings', {
        GetLlmSettings: { response: GET_LLM_SETTINGS_RESPONSE },
        UpdateLlmSettings: { request: UPDATE_LLM_SETTINGS_REQUEST },
        SetLlmProviderKey: { request: SET_LLM_PROVIDER_KEY_REQUEST },
        RemoveLlmProviderKey: {},
      }),
    ).toEqual([]);
  });
});
