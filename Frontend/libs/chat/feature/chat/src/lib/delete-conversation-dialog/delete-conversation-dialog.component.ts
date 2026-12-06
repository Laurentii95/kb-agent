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
import { ChatConversationSummary } from '#kb-agent/chat/data-access/chat';

/**
 * Asks to confirm the deletion of a conversation; it closes with `true` when the user confirms.
 */
@Component({
  selector: 'kb-delete-conversation-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './delete-conversation-dialog.component.html',
  styleUrl: './delete-conversation-dialog.component.scss',
})
export class DeleteConversationDialogComponent {
  constructor(
    @Inject(MAT_DIALOG_DATA)
    protected readonly conversation: ChatConversationSummary,
  ) {}
}
