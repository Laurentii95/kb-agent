import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import {
  LlmSettings,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { LlmSettingsComponent } from './llm-settings.component';

const SETTINGS: LlmSettings = {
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

describe('LlmSettingsComponent', () => {
  it('loads the settings and shows their cards', async () => {
    const llmSettingsFacade = {
      settings: signal<LlmSettings | null>(SETTINGS).asReadonly(),
      load: vi.fn(() => Promise.resolve()),
    };
    await render(LlmSettingsComponent, {
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: LlmSettingsFacade, useValue: llmSettingsFacade },
      ],
    });

    expect(llmSettingsFacade.load).toHaveBeenCalledOnce();
    expect(screen.getByText('admin.llmSettings.keys.title')).toBeTruthy();
    expect(
      screen.getByText('admin.llmSettings.defaultModel.title'),
    ).toBeTruthy();
  });
});
