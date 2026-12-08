import { signal } from '@angular/core';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  Member,
  MemberLlmAccess,
  MemberLlmAccessFacade,
} from '#kb-agent/admin/data-access/members';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { MemberLlmAccessDialogComponent } from './member-llm-access-dialog.component';

const SAVE = { name: 'admin.members.llmAccess.save' };

const ALL_MODELS = { name: 'admin.members.llmAccess.allModels' };

const MEMBER: Member = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  email: 'grace@example.com',
  role: 'Member',
  joinedAt: '2026-12-03T10:00:00+00:00',
  canChangeRole: true,
  canRemove: true,
  canTransferOwnership: false,
  canChangeLlmAccess: true,
};

const ACCESS: MemberLlmAccess = {
  membershipId: MEMBER.id,
  allModels: true,
  providers: [],
  categories: [],
  modelIds: [],
  monthlyLimitUsd: null,
  month: '2026-12-01',
  spentUsd: 2.5,
  models: [
    {
      id: 'claude-fast',
      provider: 'Anthropic',
      displayName: 'Claude Fast',
      category: 'Fast',
    },
    {
      id: 'gpt-balanced',
      provider: 'OpenAI',
      displayName: 'GPT Balanced',
      category: 'Balanced',
    },
  ],
};

async function renderDialog(
  access: MemberLlmAccess,
  save: () => Promise<void> = () => Promise.resolve(),
) {
  const facade = {
    access: signal<MemberLlmAccess | null>(access),
    load: vi.fn(() => Promise.resolve()),
    save: vi.fn(save),
  };
  const dialogRef = { close: vi.fn() };
  await render(MemberLlmAccessDialogComponent, {
    providers: [
      provideTranslateService(),
      { provide: MAT_DIALOG_DATA, useValue: MEMBER },
      { provide: MatDialogRef, useValue: dialogRef },
      { provide: MemberLlmAccessFacade, useValue: facade },
      { provide: PreferencesFacade, useValue: { language: signal('en') } },
    ],
  });
  return { facade, dialogRef };
}

describe('MemberLlmAccessDialogComponent', () => {
  it('loads the access of the member', async () => {
    const { facade } = await renderDialog(ACCESS);

    expect(facade.load).toHaveBeenCalledWith(MEMBER.id);
    expect(
      screen.getByRole<HTMLInputElement>('checkbox', ALL_MODELS).checked,
    ).toBe(true);
    expect(screen.queryByRole('checkbox', { name: /Claude Fast/ })).toBeNull();
  });

  it('saves a restricted access with a limit and closes', async () => {
    const { facade, dialogRef } = await renderDialog(ACCESS);

    fireEvent.click(screen.getByRole('checkbox', ALL_MODELS));
    fireEvent.click(
      await screen.findByRole('checkbox', {
        name: 'admin.llmSettings.providers.OpenAI',
      }),
    );
    fireEvent.click(screen.getByRole('checkbox', { name: /Claude Fast/ }));
    fireEvent.input(
      screen.getByRole('textbox', {
        name: 'admin.members.llmAccess.monthlyLimit',
      }),
      { target: { value: '12,5' } },
    );
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalled());
    expect(facade.save).toHaveBeenCalledWith(MEMBER.id, {
      allModels: false,
      providers: ['OpenAI'],
      categories: [],
      modelIds: ['claude-fast'],
      monthlyLimitUsd: 12.5,
    });
  });

  it('keeps the selected models the tenant cannot use now', async () => {
    const { facade } = await renderDialog({
      ...ACCESS,
      allModels: false,
      modelIds: ['claude-fast', 'retired-model'],
    });

    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() => expect(facade.save).toHaveBeenCalled());
    expect(facade.save).toHaveBeenCalledWith(
      MEMBER.id,
      expect.objectContaining({ modelIds: ['claude-fast', 'retired-model'] }),
    );
  });

  it('refuses an invalid limit without saving', async () => {
    const { facade } = await renderDialog(ACCESS);

    fireEvent.input(
      screen.getByRole('textbox', {
        name: 'admin.members.llmAccess.monthlyLimit',
      }),
      { target: { value: '-3' } },
    );
    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('admin.llmSettings.validation.usageLimitInvalid'),
    ).toBeTruthy();
    expect(facade.save).not.toHaveBeenCalled();
  });

  it('stays open when the backend refuses the change', async () => {
    const { dialogRef } = await renderDialog(ACCESS, () =>
      Promise.reject(new Error('conflict')),
    );

    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(screen.getByRole('button', SAVE).hasAttribute('disabled')).toBe(
        false,
      ),
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
