import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Member, MembersFacade } from '#kb-agent/admin/data-access/members';
import { ChangeRoleDialogComponent } from './change-role-dialog.component';

const SAVE = { name: 'admin.members.changeRole.save' };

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

async function renderDialog(
  changeRole: () => Promise<void> = () => Promise.resolve(),
) {
  const facade = { changeRole: vi.fn(changeRole) };
  const dialogRef = { close: vi.fn() };
  await render(ChangeRoleDialogComponent, {
    providers: [
      provideTranslateService(),
      { provide: MAT_DIALOG_DATA, useValue: MEMBER },
      { provide: MatDialogRef, useValue: dialogRef },
      { provide: MembersFacade, useValue: facade },
    ],
  });
  return { facade, dialogRef };
}

describe('ChangeRoleDialogComponent', () => {
  it('saves the chosen role and closes', async () => {
    const { facade, dialogRef } = await renderDialog();

    fireEvent.click(screen.getByRole('combobox'));
    fireEvent.click(
      await screen.findByRole('option', { name: 'admin.roles.Admin' }),
    );
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalled());
    expect(facade.changeRole).toHaveBeenCalledWith(MEMBER, 'Admin');
  });

  it('never offers the owner role', async () => {
    await renderDialog();

    fireEvent.click(screen.getByRole('combobox'));

    expect(
      await screen.findByRole('option', { name: 'admin.roles.Member' }),
    ).toBeTruthy();
    expect(
      screen.queryByRole('option', { name: 'admin.roles.Owner' }),
    ).toBeNull();
  });

  it('stays open when the backend refuses the change', async () => {
    const { dialogRef } = await renderDialog(() =>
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
