import { Injectable } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom } from 'rxjs';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import {
  CollectionDialogComponent,
  CollectionDialogData,
} from './collection-dialog/collection-dialog.component';
import { DeleteCollectionDialogComponent } from './delete-collection-dialog/delete-collection-dialog.component';

/**
 * The actions on collections that need the user's input: creation and edit in a dialog, deletion after a confirmation.
 */
@Injectable({ providedIn: 'root' })
export class CollectionActionsService {
  constructor(
    private readonly _dialog: MatDialog,
    private readonly _collectionsFacade: CollectionsFacade,
  ) {}

  /**
   * Opens the dialog that creates a collection.
   */
  public create(): void {
    this._openEditor(null);
  }

  /**
   * Opens the dialog that edits the name and the description of a collection.
   *
   * @param collection The collection as the user sees it.
   */
  public edit(collection: Collection): void {
    this._openEditor(collection);
  }

  /**
   * Asks the user to confirm the deletion of a collection, then deletes it.
   *
   * @param collection The collection to delete.
   * @returns Whether the collection was deleted.
   */
  public async delete(collection: Collection): Promise<boolean> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(DeleteCollectionDialogComponent, { data: collection })
        .afterClosed(),
    );
    if (confirmed !== true) {
      return false;
    }
    return this._collectionsFacade.delete(collection).then(
      () => true,
      () => false,
    );
  }

  private _openEditor(collection: CollectionDialogData): void {
    this._dialog.open(CollectionDialogComponent, { data: collection });
  }
}
