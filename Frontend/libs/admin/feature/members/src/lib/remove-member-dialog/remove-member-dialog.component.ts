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
import { Member } from '#kb-agent/admin/data-access/members';

/**
 * Asks to confirm the removal of a member from the tenant; it closes with `true` when the user confirms.
 */
@Component({
  selector: 'kb-remove-member-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './remove-member-dialog.component.html',
  styleUrl: './remove-member-dialog.component.scss',
})
export class RemoveMemberDialogComponent {
  constructor(@Inject(MAT_DIALOG_DATA) protected readonly member: Member) {}
}
