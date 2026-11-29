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
import { CollectionDocument } from '#kb-agent/documents/data-access/documents';

/**
 * Asks to confirm the deletion of a document; it closes with `true` when the user confirms.
 */
@Component({
  selector: 'kb-delete-document-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './delete-document-dialog.component.html',
  styleUrl: './delete-document-dialog.component.scss',
})
export class DeleteDocumentDialogComponent {
  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly document: CollectionDocument,
  ) {}
}
