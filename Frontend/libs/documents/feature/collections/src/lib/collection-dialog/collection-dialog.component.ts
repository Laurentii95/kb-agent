import { Component, Inject, signal, WritableSignal } from '@angular/core';
import {
  form,
  FormField,
  submit,
  validateStandardSchema,
} from '@angular/forms/signals';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogRef,
  MatDialogTitle,
} from '@angular/material/dialog';
import {
  MatError,
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { TranslatePipe } from '@ngx-translate/core';
import {
  Collection,
  CollectionChanges,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import { COLLECTION_FORM, CollectionForm } from './collection-form.schema';

/**
 * The collection a dialog edits, or `null` to create a new one.
 */
export type CollectionDialogData = Collection | null;

/**
 * The dialog that creates a collection, or edits the name and the description of one; it closes once saved and
 * shakes when the backend refuses the changes.
 */
@Component({
  selector: 'kb-collection-dialog',
  imports: [
    FormField,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    MatError,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatPrefix,
    TranslatePipe,
  ],
  templateUrl: './collection-dialog.component.html',
  styleUrl: './collection-dialog.component.scss',
})
export class CollectionDialogComponent {
  protected readonly editing: boolean;
  protected readonly collectionForm;
  protected readonly shaking = signal(false);

  private readonly _model: WritableSignal<CollectionForm>;

  constructor(
    @Inject(MAT_DIALOG_DATA) private readonly _collection: CollectionDialogData,
    private readonly _dialogRef: MatDialogRef<CollectionDialogComponent>,
    private readonly _collectionsFacade: CollectionsFacade,
  ) {
    this.editing = _collection !== null;
    this._model = signal<CollectionForm>({
      name: _collection?.name ?? '',
      description: _collection?.description ?? '',
    });
    this.collectionForm = form(this._model, (path) =>
      validateStandardSchema(path, COLLECTION_FORM),
    );
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.collectionForm, () => this._save());
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }

  private async _save(): Promise<undefined> {
    await this._send(this._changes()).then(
      () => this._dialogRef.close(),
      () => this.shaking.set(true),
    );
    return undefined;
  }

  private _send(changes: CollectionChanges): Promise<Collection> {
    return this._collection === null
      ? this._collectionsFacade.create(changes)
      : this._collectionsFacade.update(this._collection, changes);
  }

  private _changes(): CollectionChanges {
    const { name, description } = this._model();
    const trimmed = description.trim();
    return { name: name.trim(), description: trimmed === '' ? null : trimmed };
  }
}
