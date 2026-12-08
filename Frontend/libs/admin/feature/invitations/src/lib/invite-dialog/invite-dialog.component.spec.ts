import { MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  Invitation,
  InvitationsFacade,
} from '#kb-agent/admin/data-access/invitations';
import { InviteDialogComponent } from './invite-dialog.component';

const EMAIL = 'admin.invitations.fields.email';
const SEND = { name: 'admin.invitations.dialog.send' };

const INVITATION: Invitation = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  email: 'ada@example.com',
  role: 'Member',
  status: 'Pending',
  createdAt: '2026-12-01T10:00:00+00:00',
  expiresAt: '2026-12-08T10:00:00+00:00',
};

async function renderDialog(
  invite: () => Promise<Invitation> = () => Promise.resolve(INVITATION),
) {
  const facade = { invite: vi.fn(invite) };
  const dialogRef = { close: vi.fn() };
  await render(InviteDialogComponent, {
    providers: [
      provideTranslateService(),
      { provide: MatDialogRef, useValue: dialogRef },
      { provide: InvitationsFacade, useValue: facade },
    ],
  });
  return { facade, dialogRef };
}

function typeEmail(value: string): void {
  fireEvent.input(screen.getByLabelText(EMAIL), { target: { value } });
}

describe('InviteDialogComponent', () => {
  it('invites the address as a member by default and closes', async () => {
    const { facade, dialogRef } = await renderDialog();

    typeEmail('ada@example.com');
    fireEvent.click(screen.getByRole('button', SEND));

    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalled());
    expect(facade.invite).toHaveBeenCalledWith({
      email: 'ada@example.com',
      role: 'Member',
    });
  });

  it('invites the address with the chosen role', async () => {
    const { facade } = await renderDialog();

    typeEmail('ada@example.com');
    fireEvent.click(screen.getByRole('combobox'));
    fireEvent.click(
      await screen.findByRole('option', {
        name: 'admin.invitations.roles.Admin',
      }),
    );
    fireEvent.click(screen.getByRole('button', SEND));

    await vi.waitFor(() =>
      expect(facade.invite).toHaveBeenCalledWith({
        email: 'ada@example.com',
        role: 'Admin',
      }),
    );
  });

  it('shows an invalid address without sending', async () => {
    const { facade } = await renderDialog();

    typeEmail('ada');
    fireEvent.click(screen.getByRole('button', SEND));

    expect(
      await screen.findByText('admin.invitations.validation.emailInvalid'),
    ).toBeTruthy();
    expect(facade.invite).not.toHaveBeenCalled();
  });

  it('stays open when the backend refuses the invitation', async () => {
    const { dialogRef } = await renderDialog(() =>
      Promise.reject(new Error('conflict')),
    );

    typeEmail('ada@example.com');
    fireEvent.click(screen.getByRole('button', SEND));

    await vi.waitFor(() =>
      expect(screen.getByRole('button', SEND).hasAttribute('disabled')).toBe(
        false,
      ),
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
