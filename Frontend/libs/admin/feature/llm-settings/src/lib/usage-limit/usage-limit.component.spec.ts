import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen, within } from '@testing-library/angular';
import {
  UsageLimit,
  UsageLimitFacade,
} from '#kb-agent/admin/data-access/llm-settings';
import { ApiProblemError } from '#kb-agent/shared/data-access/http';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { UsageLimitComponent } from './usage-limit.component';

const SAVE = { name: /admin.llmSettings.usageLimit.save/ };

const LIMIT_FIELD = { name: 'admin.llmSettings.usageLimit.monthlyLimit' };

const USAGE_LIMIT: UsageLimit = {
  monthlyLimitUsd: 50,
  month: '2026-12-01',
  spentUsd: 12.5,
};

const INVALID_LIMIT = new ApiProblemError({
  status: 400,
  title: 'Error',
  detail: 'Invalid request',
  code: 'validation',
  errors: { monthlyLimitUsd: ['The spending limit is not valid.'] },
});

async function renderSection(usageLimit: UsageLimit) {
  const usageLimitFacade = { save: vi.fn(() => Promise.resolve()) };
  const failed = vi.fn();
  await render(UsageLimitComponent, {
    providers: [
      provideTranslateService(),
      { provide: UsageLimitFacade, useValue: usageLimitFacade },
      { provide: PreferencesFacade, useValue: { language: signal('en') } },
    ],
    inputs: { usageLimit },
    on: { failed },
  });
  return { usageLimitFacade, failed };
}

function enterLimit(value: string): void {
  fireEvent.input(screen.getByRole('textbox', LIMIT_FIELD), {
    target: { value },
  });
}

describe('UsageLimitComponent', () => {
  it('shows the current limit in its field', async () => {
    await renderSection(USAGE_LIMIT);

    expect(
      screen.getByRole<HTMLInputElement>('textbox', LIMIT_FIELD).value,
    ).toBe('50');
    expect(
      screen.queryByText('admin.llmSettings.usageLimit.reached'),
    ).toBeNull();
  });

  it('saves the limit entered with a decimal comma', async () => {
    const { usageLimitFacade } = await renderSection(USAGE_LIMIT);

    enterLimit('12,5');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(usageLimitFacade.save).toHaveBeenCalledWith(12.5),
    );
  });

  it('saves no limit when the field is empty', async () => {
    const { usageLimitFacade } = await renderSection(USAGE_LIMIT);

    enterLimit('');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(usageLimitFacade.save).toHaveBeenCalledWith(null),
    );
  });

  it('refuses an amount with more than two decimals', async () => {
    const { usageLimitFacade } = await renderSection(USAGE_LIMIT);

    enterLimit('1.234');
    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('admin.llmSettings.validation.usageLimitInvalid'),
    ).toBeTruthy();
    expect(usageLimitFacade.save).not.toHaveBeenCalled();
  });

  it('shows why the limit was refused under the field', async () => {
    const { usageLimitFacade, failed } = await renderSection(USAGE_LIMIT);
    usageLimitFacade.save.mockRejectedValueOnce(INVALID_LIMIT);

    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('The spending limit is not valid.'),
    ).toBeTruthy();
    expect(failed).toHaveBeenCalledOnce();
  });

  it('warns that the limit is reached', async () => {
    await renderSection({ ...USAGE_LIMIT, spentUsd: 50 });

    expect(
      within(screen.getByRole('status')).getByText(
        'admin.llmSettings.usageLimit.reached',
      ),
    ).toBeTruthy();
  });
});
