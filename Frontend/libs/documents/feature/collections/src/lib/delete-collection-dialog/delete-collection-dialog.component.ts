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
import { Collection } from '#kb-agent/documents/data-access/collections';

/**
 * Asks to confirm the deletion of a collection; it closes with `true` when the user confirms.
 */
@Component({
  selector: 'kb-delete-collection-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './delete-collection-dialog.component.html',
  styleUrl: './delete-collection-dialog.component.scss',
})
export class DeleteCollectionDialogComponent {
  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly collection: Collection,
  ) {}
}
