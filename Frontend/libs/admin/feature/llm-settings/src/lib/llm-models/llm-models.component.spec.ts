import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  LlmSettings,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { LlmModelsComponent } from './llm-models.component';

const SAVE = { name: 'admin.llmSettings.models.save' };

const SETTINGS: LlmSettings = {
  providerKeys: [
    {
      provider: 'Anthropic',
      keySuffix: 'wxyz',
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

const NOT_ENABLED = new ApiProblemError({
  status: 400,
  title: 'Error',
  detail: 'Invalid request',
  code: 'validation',
  errors: { defaultModelId: ['The default model is not enabled.'] },
});

async function renderSection(settings: LlmSettings) {
  const llmSettingsFacade = {
    saveModels: vi.fn(() => Promise.resolve()),
  };
  await render(LlmModelsComponent, {
    providers: [
      provideTranslateService(),
      { provide: LlmSettingsFacade, useValue: llmSettingsFacade },
    ],
    inputs: { settings },
  });
  return { llmSettingsFacade };
}

function toggle(name: RegExp): void {
  fireEvent.click(screen.getByRole('checkbox', { name }));
}

async function chooseDefault(name: RegExp): Promise<void> {
  fireEvent.click(screen.getByRole('combobox'));
  fireEvent.click(await screen.findByRole('option', { name }));
}

describe('LlmModelsComponent', () => {
  it('groups the models by category and checks the enabled ones', async () => {
    await renderSection(SETTINGS);

    expect(
      screen.getByRole('heading', {
        name: 'admin.llmSettings.categories.Fast',
      }),
    ).toBeTruthy();
    expect(
      screen.getByRole('heading', {
        name: 'admin.llmSettings.categories.Advanced',
      }),
    ).toBeTruthy();
    expect(
      screen.queryByRole('heading', {
        name: 'admin.llmSettings.categories.Balanced',
      }),
    ).toBeNull();
    expect(
      screen.getByRole<HTMLInputElement>('checkbox', { name: /Haiku/ }).checked,
    ).toBe(true);
    expect(
      screen.getByRole<HTMLInputElement>('checkbox', { name: /Opus/ }).checked,
    ).toBe(false);
  });

  it('saves the enabled models with the default model chosen among them', async () => {
    const { llmSettingsFacade } = await renderSection(SETTINGS);

    toggle(/Opus/);
    await chooseDefault(/Claude Opus 5.5/);
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(llmSettingsFacade.saveModels).toHaveBeenCalledWith(
        ['claude-haiku-5-5', 'claude-opus-5-5'],
        'claude-opus-5-5',
      ),
    );
  });

  it('saves no model and no default model when every model is disabled', async () => {
    const { llmSettingsFacade } = await renderSection({
      ...SETTINGS,
      defaultModelId: null,
    });

    toggle(/Haiku/);
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(llmSettingsFacade.saveModels).toHaveBeenCalledWith([], null),
    );
    expect(
      screen.getByText('admin.llmSettings.models.noneEnabled'),
    ).toBeTruthy();
  });

  it('asks for another default model when the default one is disabled', async () => {
    const { llmSettingsFacade } = await renderSection({
      ...SETTINGS,
      enabledModelIds: ['claude-haiku-5-5', 'claude-opus-5-5'],
    });

    toggle(/Haiku/);
    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText(
        'admin.llmSettings.validation.defaultModelNotEnabled',
      ),
    ).toBeTruthy();
    expect(llmSettingsFacade.saveModels).not.toHaveBeenCalled();
  });

  it('shows why the default model was refused under the field', async () => {
    const { llmSettingsFacade } = await renderSection(SETTINGS);
    llmSettingsFacade.saveModels.mockRejectedValueOnce(NOT_ENABLED);

    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('The default model is not enabled.'),
    ).toBeTruthy();
  });

  it('asks for a provider key while no model can be enabled', async () => {
    await renderSection({
      ...SETTINGS,
      defaultModelId: null,
      models: [],
      enabledModelIds: [],
    });

    expect(screen.getByText('admin.llmSettings.models.noModels')).toBeTruthy();
    expect(screen.queryByRole('checkbox')).toBeNull();
  });
});
