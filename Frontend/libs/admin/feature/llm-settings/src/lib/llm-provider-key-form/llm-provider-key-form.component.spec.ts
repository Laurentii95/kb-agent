import { MatDialog } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { of } from 'rxjs';
import {
  LlmProviderKey,
  LlmSettingsFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { LlmProviderKeyFormComponent } from './llm-provider-key-form.component';

const API_KEY = 'admin.llmSettings.keys.apiKey';
const SAVE = { name: /admin.llmSettings.keys.save/ };
const REMOVE = { name: /admin.llmSettings.keys.remove.action/ };
const CONFIGURED: LlmProviderKey = {
  provider: 'Anthropic',
  keySuffix: 'x9Qa',
  updatedAt: '2026-12-01T09:30:00+00:00',
};
const MISSING: LlmProviderKey = {
  provider: 'Anthropic',
  keySuffix: null,
  updatedAt: null,
};
const REJECTED = new ApiProblemError({
  status: 400,
  title: 'Error',
  detail: 'Invalid request',
  code: 'validation',
  errors: { apiKey: ['The provider rejected the key.'] },
});

async function renderForm(providerKey: LlmProviderKey, confirmed = true) {
  const llmSettingsFacade = {
    setProviderKey: vi.fn(() => Promise.resolve()),
    removeProviderKey: vi.fn(() => Promise.resolve()),
  };
  const dialog = { open: vi.fn(() => ({ afterClosed: () => of(confirmed) })) };
  const failed = vi.fn();
  await render(LlmProviderKeyFormComponent, {
    providers: [
      provideTranslateService(),
      { provide: LlmSettingsFacade, useValue: llmSettingsFacade },
      { provide: MatDialog, useValue: dialog },
    ],
    inputs: { providerKey },
    on: { failed },
  });
  return { llmSettingsFacade, dialog, failed };
}

function typeKey(value: string): void {
  fireEvent.input(screen.getByLabelText(API_KEY), { target: { value } });
}

describe('LlmProviderKeyFormComponent', () => {
  it('saves the trimmed key and clears the field', async () => {
    const { llmSettingsFacade } = await renderForm(MISSING);

    typeKey('  sk-ant-test-x9Qa ');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(llmSettingsFacade.setProviderKey).toHaveBeenCalledWith(
        'Anthropic',
        'sk-ant-test-x9Qa',
      ),
    );
    await vi.waitFor(() =>
      expect(screen.getByLabelText<HTMLInputElement>(API_KEY).value).toBe(''),
    );
  });

  it('asks for the key before saving', async () => {
    const { llmSettingsFacade } = await renderForm(MISSING);

    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('admin.llmSettings.validation.apiKeyRequired'),
    ).toBeTruthy();
    expect(llmSettingsFacade.setProviderKey).not.toHaveBeenCalled();
  });

  it('shows the rejection of the provider under the field', async () => {
    const { llmSettingsFacade, failed } = await renderForm(MISSING);
    llmSettingsFacade.setProviderKey.mockRejectedValueOnce(REJECTED);

    typeKey('sk-ant-wrong-key');
    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('The provider rejected the key.'),
    ).toBeTruthy();
    expect(failed).toHaveBeenCalledOnce();
  });

  it('offers the removal only when a key is configured', async () => {
    await renderForm(MISSING);

    expect(screen.queryByRole('button', REMOVE)).toBeNull();
  });

  it('removes the key once the user confirms', async () => {
    const { llmSettingsFacade, dialog } = await renderForm(CONFIGURED);

    fireEvent.click(screen.getByRole('button', REMOVE));

    await vi.waitFor(() =>
      expect(llmSettingsFacade.removeProviderKey).toHaveBeenCalledWith(
        'Anthropic',
      ),
    );
    expect(dialog.open).toHaveBeenCalledOnce();
  });

  it('keeps the key when the user does not confirm', async () => {
    const { llmSettingsFacade, dialog } = await renderForm(CONFIGURED, false);

    fireEvent.click(screen.getByRole('button', REMOVE));

    await vi.waitFor(() => expect(dialog.open).toHaveBeenCalledOnce());
    expect(llmSettingsFacade.removeProviderKey).not.toHaveBeenCalled();
  });
});
