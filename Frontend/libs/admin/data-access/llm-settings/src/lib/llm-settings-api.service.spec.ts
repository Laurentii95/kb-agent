import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import * as z from 'zod';
import { LlmSettingsApiService } from './llm-settings-api.service';

const NO_CONTENT = { status: 204, statusText: 'No Content' };

const SETTINGS = {
  providerKeys: [
    {
      provider: 'Anthropic',
      keySuffix: 'x9Qa',
      updatedAt: '2026-12-01T09:30:00+00:00',
      paidTierRequired: false,
    },
  ],
  defaultModelId: 'claude-haiku-5-5',
  models: [
    {
      id: 'claude-haiku-5-5',
      provider: 'Anthropic',
      displayName: 'Claude Haiku 5.5',
      category: 'Fast',
    },
  ],
  enabledModelIds: ['claude-haiku-5-5'],
  canManageKeys: true,
};

describe('LlmSettingsApiService', () => {
  let llmSettingsApiService: LlmSettingsApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    llmSettingsApiService = TestBed.inject(LlmSettingsApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('reads the settings at the root of the route group', async () => {
    const settings = llmSettingsApiService.getLlmSettings();
    http
      .expectOne({ method: 'GET', url: '/api/internal/admin/llm-settings' })
      .flush(SETTINGS);

    await expect(settings).resolves.toEqual(SETTINGS);
  });

  it('rejects settings that do not match the contract', async () => {
    const settings = llmSettingsApiService.getLlmSettings();
    http.expectOne('/api/internal/admin/llm-settings').flush({
      ...SETTINGS,
      models: [{ ...SETTINGS.models[0], category: 'Huge' }],
    });

    await expect(settings).rejects.toBeInstanceOf(z.ZodError);
  });

  it('replaces the enabled models and the default model', async () => {
    const saved = llmSettingsApiService.updateLlmSettings({
      enabledModelIds: [],
      defaultModelId: null,
    });
    const request = http.expectOne({
      method: 'PUT',
      url: '/api/internal/admin/llm-settings',
    });
    request.flush(null, NO_CONTENT);

    expect(request.request.body).toEqual({
      enabledModelIds: [],
      defaultModelId: null,
    });
    await expect(saved).resolves.toBeUndefined();
  });

  it('stores the key of a provider', async () => {
    const saved = llmSettingsApiService.setLlmProviderKey('Anthropic', {
      apiKey: 'sk-ant-test-x9Qa',
      paidTierConfirmed: false,
    });
    const request = http.expectOne({
      method: 'PUT',
      url: '/api/internal/admin/llm-settings/provider-keys/Anthropic',
    });
    request.flush(null, NO_CONTENT);

    expect(request.request.body).toEqual({
      apiKey: 'sk-ant-test-x9Qa',
      paidTierConfirmed: false,
    });
    await expect(saved).resolves.toBeUndefined();
  });

  it('removes the key of a provider', async () => {
    const removed = llmSettingsApiService.removeLlmProviderKey('Anthropic');
    http
      .expectOne({
        method: 'DELETE',
        url: '/api/internal/admin/llm-settings/provider-keys/Anthropic',
      })
      .flush(null, NO_CONTENT);

    await expect(removed).resolves.toBeUndefined();
  });
});
