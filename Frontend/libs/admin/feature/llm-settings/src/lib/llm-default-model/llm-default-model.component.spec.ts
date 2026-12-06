import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  LlmSettings,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { LlmDefaultModelComponent } from './llm-default-model.component';

const SAVE = { name: /admin.llmSettings.defaultModel.save/ };
const SETTINGS: LlmSettings = {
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
    {
      id: 'claude-opus-5-5',
      provider: 'Anthropic',
      displayName: 'Claude Opus 5.5',
      category: 'Advanced',
    },
  ],
  enabledModelIds: ['claude-haiku-5-5'],
  canManageKeys: false,
};
const UNAVAILABLE = new ApiProblemError({
  status: 400,
  title: 'Error',
  detail: 'Invalid request',
  code: 'validation',
  errors: { defaultModelId: ['The model is not available.'] },
});

async function renderCard(settings: LlmSettings) {
  const llmSettingsFacade = {
    saveModels: vi.fn(() => Promise.resolve()),
  };
  await render(LlmDefaultModelComponent, {
    providers: [
      provideTranslateService(),
      { provide: LlmSettingsFacade, useValue: llmSettingsFacade },
    ],
    inputs: { settings },
  });
  return { llmSettingsFacade };
}

async function choose(option: string | RegExp): Promise<void> {
  fireEvent.click(screen.getByRole('combobox'));
  fireEvent.click(await screen.findByRole('option', { name: option }));
}

describe('LlmDefaultModelComponent', () => {
  it('saves the chosen model', async () => {
    const { llmSettingsFacade } = await renderCard(SETTINGS);

    await choose(/Claude Opus 5.5/);
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(llmSettingsFacade.saveModels).toHaveBeenCalledWith(
        ['claude-opus-5-5'],
        'claude-opus-5-5',
      ),
    );
  });

  it('saves no model when none is chosen', async () => {
    const { llmSettingsFacade } = await renderCard(SETTINGS);

    await choose('admin.llmSettings.defaultModel.none');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(llmSettingsFacade.saveModels).toHaveBeenCalledWith([], null),
    );
  });

  it('shows why the model cannot be used under the field', async () => {
    const { llmSettingsFacade } = await renderCard(SETTINGS);
    llmSettingsFacade.saveModels.mockRejectedValueOnce(UNAVAILABLE);

    fireEvent.click(screen.getByRole('button', SAVE));

    expect(await screen.findByText('The model is not available.')).toBeTruthy();
  });

  it('asks for a provider key while no model can be used', async () => {
    await renderCard({ ...SETTINGS, defaultModelId: null, models: [] });

    expect(
      screen.getByText('admin.llmSettings.defaultModel.noModels'),
    ).toBeTruthy();
    expect(screen.queryByRole('combobox')).toBeNull();
  });
});
