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
  CollectionDocument,
  DocumentsFacade,
} from '#kb-agent/documents/data-access/documents';
import { DOCUMENT_FORM, DocumentForm } from './document-form.schema';

/**
 * The dialog that renames a document; it closes once saved and shakes when the backend refuses the name.
 */
@Component({
  selector: 'kb-rename-document-dialog',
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
  templateUrl: './rename-document-dialog.component.html',
  styleUrl: './rename-document-dialog.component.scss',
})
export class RenameDocumentDialogComponent {
  protected readonly documentForm;
  protected readonly shaking = signal(false);

  private readonly _model: WritableSignal<DocumentForm>;

  constructor(
    @Inject(MAT_DIALOG_DATA) private readonly _document: CollectionDocument,
    private readonly _dialogRef: MatDialogRef<RenameDocumentDialogComponent>,
    private readonly _documentsFacade: DocumentsFacade,
  ) {
    this._model = signal<DocumentForm>({ name: _document.name });
    this.documentForm = form(this._model, (path) =>
      validateStandardSchema(path, DOCUMENT_FORM),
    );
  }

  protected async save(event: Event): Promise<void> {
    event.preventDefault();
    await submit(this.documentForm, () => this._save());
  }

  protected stopShaking(): void {
    this.shaking.set(false);
  }

  private async _save(): Promise<undefined> {
    await this._documentsFacade
      .rename(this._document, this._model().name.trim())
      .then(
        () => this._dialogRef.close(),
        () => this.shaking.set(true),
      );
    return undefined;
  }
}
