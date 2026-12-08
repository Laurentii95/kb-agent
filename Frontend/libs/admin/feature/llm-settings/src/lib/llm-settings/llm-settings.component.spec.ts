import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import {
  LlmSettings,
  LlmSettingsFacade,
  UsageLimit,
  UsageLimitFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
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

const USAGE_LIMIT: UsageLimit = {
  monthlyLimitUsd: null,
  month: '2026-12-01',
  spentUsd: 0,
};

describe('LlmSettingsComponent', () => {
  it('loads the settings and the usage limit and shows their sections', async () => {
    const llmSettingsFacade = {
      settings: signal<LlmSettings | null>(SETTINGS).asReadonly(),
      load: vi.fn(() => Promise.resolve()),
    };
    const usageLimitFacade = {
      usageLimit: signal<UsageLimit | null>(USAGE_LIMIT).asReadonly(),
      load: vi.fn(() => Promise.resolve()),
    };
    await render(LlmSettingsComponent, {
      providers: [
        provideRouter([]),
        provideHttpClient(),
        provideHttpClientTesting(),
        provideTranslateService(),
        { provide: LlmSettingsFacade, useValue: llmSettingsFacade },
        { provide: UsageLimitFacade, useValue: usageLimitFacade },
        { provide: PreferencesFacade, useValue: { language: signal('en') } },
      ],
    });

    expect(llmSettingsFacade.load).toHaveBeenCalledOnce();
    expect(screen.getByText('admin.llmSettings.keys.title')).toBeTruthy();
    expect(screen.getByText('admin.llmSettings.models.title')).toBeTruthy();
    expect(usageLimitFacade.load).toHaveBeenCalledOnce();
    expect(screen.getByText('admin.llmSettings.usageLimit.title')).toBeTruthy();
  });
});
