import { TestBed } from '@angular/core/testing';
import { LlmSettingsApiService } from './llm-settings-api.service';
import { LlmSettings, LlmSettingsFacade } from './llm-settings.facade';

const WITH_KEY: LlmSettings = {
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

const WITHOUT_KEY: LlmSettings = {
  providerKeys: [
    {
      provider: 'Anthropic',
      keySuffix: null,
      updatedAt: null,
      paidTierRequired: false,
    },
  ],
  defaultModelId: null,
  models: [],
  enabledModelIds: [],
  canManageKeys: true,
};

type LlmSettingsApi = Pick<
  LlmSettingsApiService,
  | 'getLlmSettings'
  | 'updateLlmSettings'
  | 'setLlmProviderKey'
  | 'removeLlmProviderKey'
>;

function fakeApi(settings: LlmSettings[]) {
  return {
    getLlmSettings: vi.fn<LlmSettingsApi['getLlmSettings']>(() =>
      Promise.resolve(settings.shift() ?? WITHOUT_KEY),
    ),
    updateLlmSettings: vi.fn(() => Promise.resolve()),
    setLlmProviderKey: vi.fn(() => Promise.resolve()),
    removeLlmProviderKey: vi.fn(() => Promise.resolve()),
  } satisfies LlmSettingsApi;
}

function createFacade(api: LlmSettingsApi): LlmSettingsFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: LlmSettingsApiService, useValue: api }],
  });
  return TestBed.inject(LlmSettingsFacade);
}

describe('LlmSettingsFacade', () => {
  it('has no settings before loading', () => {
    const facade = createFacade(fakeApi([]));

    expect(facade.settings()).toBeNull();
  });

  it('loads the settings', async () => {
    const facade = createFacade(fakeApi([WITH_KEY]));

    await facade.load();

    expect(facade.settings()).toEqual(WITH_KEY);
  });

  it('stores a provider key and reloads the settings', async () => {
    const api = fakeApi([WITH_KEY]);
    const facade = createFacade(api);

    await facade.setProviderKey('Anthropic', 'sk-ant-test-x9Qa', false);

    expect(api.setLlmProviderKey).toHaveBeenCalledWith('Anthropic', {
      apiKey: 'sk-ant-test-x9Qa',
      paidTierConfirmed: false,
    });
    expect(facade.settings()).toEqual(WITH_KEY);
  });

  it('keeps the settings when the provider rejects the key', async () => {
    const api = fakeApi([WITHOUT_KEY]);
    api.setLlmProviderKey.mockRejectedValueOnce(new Error('rejected'));
    const facade = createFacade(api);
    await facade.load();

    await expect(
      facade.setProviderKey('Anthropic', 'sk-ant-wrong', false),
    ).rejects.toThrow('rejected');

    expect(api.getLlmSettings).toHaveBeenCalledTimes(1);
    expect(facade.settings()).toEqual(WITHOUT_KEY);
  });

  it('removes a provider key and reloads the settings', async () => {
    const api = fakeApi([WITH_KEY, WITHOUT_KEY]);
    const facade = createFacade(api);
    await facade.load();

    await facade.removeProviderKey('Anthropic');

    expect(api.removeLlmProviderKey).toHaveBeenCalledWith('Anthropic');
    expect(facade.settings()).toEqual(WITHOUT_KEY);
  });

  it('saves the enabled models with the default model and reloads the settings', async () => {
    const api = fakeApi([WITH_KEY]);
    const facade = createFacade(api);

    await facade.saveModels(['claude-haiku-5-5'], 'claude-haiku-5-5');

    expect(api.updateLlmSettings).toHaveBeenCalledWith({
      enabledModelIds: ['claude-haiku-5-5'],
      defaultModelId: 'claude-haiku-5-5',
    });
    expect(facade.settings()).toEqual(WITH_KEY);
  });
});
