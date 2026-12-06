import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import {
  LlmSettings,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { LlmProviderKeysComponent } from './llm-provider-keys.component';

const CONFIGURED: LlmSettings = {
  providerKeys: [
    {
      provider: 'Anthropic',
      keySuffix: 'x9Qa',
      updatedAt: '2026-12-01T09:30:00+00:00',
      paidTierRequired: false,
    },
  ],
  defaultModelId: null,
  models: [],
  enabledModelIds: [],
  canManageKeys: true,
};

async function renderCard(settings: LlmSettings) {
  await render(LlmProviderKeysComponent, {
    providers: [
      provideHttpClient(),
      provideHttpClientTesting(),
      provideTranslateService(),
      { provide: LlmSettingsFacade, useValue: {} },
      {
        provide: PreferencesFacade,
        useValue: { language: signal('en').asReadonly() },
      },
    ],
    inputs: { settings },
  });
}

describe('LlmProviderKeysComponent', () => {
  it('shows the configured key and lets the owner change it', async () => {
    await renderCard(CONFIGURED);

    expect(
      screen.getByText('admin.llmSettings.providers.Anthropic'),
    ).toBeTruthy();
    expect(screen.getByText('admin.llmSettings.keys.configured')).toBeTruthy();
    expect(screen.getByLabelText('admin.llmSettings.keys.apiKey')).toBeTruthy();
  });

  it('shows every provider with the state of its own key', async () => {
    await renderCard({
      ...CONFIGURED,
      providerKeys: [
        ...CONFIGURED.providerKeys,
        {
          provider: 'OpenAI',
          keySuffix: null,
          updatedAt: null,
          paidTierRequired: false,
        },
      ],
    });

    expect(
      screen.getByText('admin.llmSettings.providers.Anthropic'),
    ).toBeTruthy();
    expect(screen.getByText('admin.llmSettings.providers.OpenAI')).toBeTruthy();
    expect(screen.getByText('admin.llmSettings.keys.configured')).toBeTruthy();
    expect(screen.getByText('admin.llmSettings.keys.missing')).toBeTruthy();
  });

  it('shows the missing key without the form to a user who is not an owner', async () => {
    await renderCard({
      ...CONFIGURED,
      providerKeys: [
        {
          provider: 'Anthropic',
          keySuffix: null,
          updatedAt: null,
          paidTierRequired: false,
        },
      ],
      canManageKeys: false,
    });

    expect(screen.getByText('admin.llmSettings.keys.missing')).toBeTruthy();
    expect(screen.getByText('admin.llmSettings.keys.ownerOnly')).toBeTruthy();
    expect(screen.queryByLabelText('admin.llmSettings.keys.apiKey')).toBeNull();
  });
});
