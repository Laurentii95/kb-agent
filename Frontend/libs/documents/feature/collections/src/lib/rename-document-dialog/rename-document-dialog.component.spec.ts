import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  CollectionDocument,
  DocumentsFacade,
} from '#kb-agent/documents/data-access/documents';
import { RenameDocumentDialogComponent } from './rename-document-dialog.component';

const NAME = 'documents.documents.fields.name';
const SAVE = { name: 'documents.documents.dialog.save' };

const DOCUMENT: CollectionDocument = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  collectionId: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  name: 'Contract.pdf',
  format: 'Pdf',
  sizeBytes: 2048,
  status: 'Ready',
  failureReason: null,
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

async function renderDialog(
  rename: () => Promise<CollectionDocument> = () => Promise.resolve(DOCUMENT),
) {
  const facade = { rename: vi.fn(rename) };
  const dialogRef = { close: vi.fn() };
  await render(RenameDocumentDialogComponent, {
    providers: [
      provideTranslateService(),
      { provide: MAT_DIALOG_DATA, useValue: DOCUMENT },
      { provide: MatDialogRef, useValue: dialogRef },
      { provide: DocumentsFacade, useValue: facade },
    ],
  });
  return { facade, dialogRef };
}

function type(value: string): void {
  fireEvent.input(screen.getByLabelText(NAME), { target: { value } });
}

describe('RenameDocumentDialogComponent', () => {
  it('starts from the current name', async () => {
    await renderDialog();

    expect(screen.getByLabelText<HTMLInputElement>(NAME).value).toBe(
      'Contract.pdf',
    );
  });

  it('saves the trimmed name and closes', async () => {
    const { facade, dialogRef } = await renderDialog();

    type('  Signed contract.pdf ');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalled());
    expect(facade.rename).toHaveBeenCalledWith(DOCUMENT, 'Signed contract.pdf');
  });

  it('shows the missing name without saving', async () => {
    const { facade } = await renderDialog();

    type('   ');
    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('documents.documents.validation.nameRequired'),
    ).toBeTruthy();
    expect(facade.rename).not.toHaveBeenCalled();
  });

  it('stays open when the backend refuses the name', async () => {
    const { dialogRef } = await renderDialog(() =>
      Promise.reject(new Error('refused')),
    );

    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(
        screen.getByRole('button', SAVE).closest('form')?.classList,
      ).toContain('shake'),
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
