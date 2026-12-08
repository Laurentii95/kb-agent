import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { Member, MembersFacade } from '#kb-agent/admin/data-access/members';
import { TransferOwnershipDialogComponent } from './transfer-ownership-dialog.component';

const PASSWORD = 'admin.members.transfer.password';
const CONFIRM = { name: 'admin.members.transfer.confirm' };

const MEMBER: Member = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  email: 'grace@example.com',
  role: 'Admin',
  joinedAt: '2026-12-03T10:00:00+00:00',
  canChangeRole: true,
  canRemove: true,
  canTransferOwnership: true,
  canChangeLlmAccess: true,
};

async function renderDialog(
  transferOwnership: () => Promise<void> = () => Promise.resolve(),
) {
  const facade = { transferOwnership: vi.fn(transferOwnership) };
  const dialogRef = { close: vi.fn() };
  await render(TransferOwnershipDialogComponent, {
    providers: [
      provideTranslateService(),
      { provide: MAT_DIALOG_DATA, useValue: MEMBER },
      { provide: MatDialogRef, useValue: dialogRef },
      { provide: MembersFacade, useValue: facade },
    ],
  });
  return { facade, dialogRef };
}

function typePassword(value: string): void {
  fireEvent.input(screen.getByLabelText(PASSWORD), { target: { value } });
}

describe('TransferOwnershipDialogComponent', () => {
  it('transfers the ownership with the password and closes', async () => {
    const { facade, dialogRef } = await renderDialog();

    typePassword('Correct-horse-42');
    fireEvent.click(screen.getByRole('button', CONFIRM));

    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalled());
    expect(facade.transferOwnership).toHaveBeenCalledWith(
      MEMBER,
      'Correct-horse-42',
    );
  });

  it('asks for the password without transferring', async () => {
    const { facade } = await renderDialog();

    fireEvent.click(screen.getByRole('button', CONFIRM));

    expect(
      await screen.findByText('admin.members.validation.passwordRequired'),
    ).toBeTruthy();
    expect(facade.transferOwnership).not.toHaveBeenCalled();
  });

  it('stays open when the backend refuses the password', async () => {
    const { dialogRef } = await renderDialog(() =>
      Promise.reject(new Error('password incorrect')),
    );

    typePassword('Wrong-password-1');
    fireEvent.click(screen.getByRole('button', CONFIRM));

    await vi.waitFor(() =>
      expect(screen.getByRole('button', CONFIRM).hasAttribute('disabled')).toBe(
        false,
      ),
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
