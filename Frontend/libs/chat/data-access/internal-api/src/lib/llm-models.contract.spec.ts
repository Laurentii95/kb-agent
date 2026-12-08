import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { SEARCH_LLM_MODELS_RESPONSE } from './schemas/search-llm-models.schema';

describe('LlmModels contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'LlmModels', {
        SearchLlmModels: { response: SEARCH_LLM_MODELS_RESPONSE },
      }),
    ).toEqual([]);
  });
});
