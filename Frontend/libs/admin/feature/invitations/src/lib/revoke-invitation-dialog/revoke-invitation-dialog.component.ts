import { Component, Inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';
import { TranslatePipe } from '@ngx-translate/core';
import { Invitation } from '#kb-agent/admin/data-access/invitations';

/**
 * Asks to confirm the revocation of an invitation; it closes with `true` when the user confirms.
 */
@Component({
  selector: 'kb-revoke-invitation-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './revoke-invitation-dialog.component.html',
  styleUrl: './revoke-invitation-dialog.component.scss',
})
export class RevokeInvitationDialogComponent {
  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly invitation: Invitation,
  ) {}
}
