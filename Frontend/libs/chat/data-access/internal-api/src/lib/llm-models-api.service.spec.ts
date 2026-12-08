import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { LlmModelsApiService } from './llm-models-api.service';

const MODEL = {
  id: 'claude-haiku-5-5',
  provider: 'Anthropic',
  displayName: 'Claude Haiku 5.5',
  category: 'Fast',
  isDefault: true,
};

describe('LlmModelsApiService', () => {
  let llmModelsApiService: LlmModelsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    llmModelsApiService = TestBed.inject(LlmModelsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches the models the user can use, by category', async () => {
    const page = { items: [MODEL], totalCount: 1, offset: 0, limit: 200 };
    const found = llmModelsApiService.searchLlmModels();
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' &&
        candidate.url === '/api/internal/llm-models/search',
    );
    request.flush(page);

    expect(request.request.params.get('offset')).toBe('0');
    expect(request.request.params.get('limit')).toBe('200');
    expect(request.request.params.get('sort')).toBe('CategoryAsc');
    await expect(found).resolves.toEqual(page);
  });

  it('rejects answers that do not match the contract', async () => {
    const found = llmModelsApiService.searchLlmModels();
    http
      .expectOne(
        '/api/internal/llm-models/search?offset=0&limit=200&sort=CategoryAsc',
      )
      .flush({
        items: [{ ...MODEL, category: 'Reasoning' }],
        totalCount: 1,
        offset: 0,
        limit: 200,
      });

    await expect(found).rejects.toBeInstanceOf(z.ZodError);
  });
});
