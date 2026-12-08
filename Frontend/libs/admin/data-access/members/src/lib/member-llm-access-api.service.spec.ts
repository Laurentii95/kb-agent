import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MemberLlmAccessApiService } from './member-llm-access-api.service';
import { GetMemberLlmAccessResponse } from './schemas/get-member-llm-access.schema';

const ID = '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a';
const ACCESS_PATH = `/api/internal/admin/member-llm-access/${ID}`;

const ACCESS: GetMemberLlmAccessResponse = {
  membershipId: ID,
  allModels: false,
  providers: ['OpenAI'],
  categories: ['Fast'],
  modelIds: ['claude-opus'],
  monthlyLimitUsd: 20,
  month: '2026-12-01',
  spentUsd: 1.25,
  models: [
    {
      id: 'claude-opus',
      provider: 'Anthropic',
      displayName: 'Claude Opus',
      category: 'Advanced',
    },
  ],
};

describe('MemberLlmAccessApiService', () => {
  let api: MemberLlmAccessApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(MemberLlmAccessApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the access of a member', async () => {
    const access = api.getMemberLlmAccess(ID);
    http.expectOne({ method: 'GET', url: ACCESS_PATH }).flush(ACCESS);

    await expect(access).resolves.toEqual(ACCESS);
  });

  it('saves the access of a member', async () => {
    const change = {
      allModels: true,
      providers: [],
      categories: [],
      modelIds: [],
      monthlyLimitUsd: null,
    };
    const saved = api.updateMemberLlmAccess(ID, change);
    const request = http.expectOne({ method: 'PUT', url: ACCESS_PATH });
    request.flush(null, { status: 204, statusText: 'No Content' });

    expect(request.request.body).toEqual(change);
    await expect(saved).resolves.toBeUndefined();
  });
});
