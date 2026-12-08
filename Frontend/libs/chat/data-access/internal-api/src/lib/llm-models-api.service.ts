import { Injectable } from '@angular/core';
import { BackendHttpService } from '#kb-agent/shared/data-access/http';
import {
  LlmModelSort,
  SEARCH_LLM_MODELS_RESPONSE,
  SearchLlmModelsResponse,
} from './schemas/search-llm-models.schema';

const LLM_MODELS_ROUTE_GROUP = '/llm-models';
const BY_CATEGORY: LlmModelSort = 'CategoryAsc';
const MODELS_PAGE_SIZE = 200;

/**
 * Calls the endpoints of the backend models route group.
 */
@Injectable({ providedIn: 'root' })
export class LlmModelsApiService extends BackendHttpService {
  constructor() {
    super(LLM_MODELS_ROUTE_GROUP);
  }

  /**
   * Searches the models the signed-in user can use, from the fastest to the most capable.
   *
   * @returns The first page of models, the default one marked.
   */
  public searchLlmModels(): Promise<SearchLlmModelsResponse> {
    return this.post('/search', {}, SEARCH_LLM_MODELS_RESPONSE, {
      offset: 0,
      limit: MODELS_PAGE_SIZE,
      sort: BY_CATEGORY,
    });
  }
}
