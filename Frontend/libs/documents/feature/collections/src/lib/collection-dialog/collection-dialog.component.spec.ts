import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import {
  CollectionDialogComponent,
  CollectionDialogData,
} from './collection-dialog.component';

const NAME = 'documents.collections.fields.name';
const DESCRIPTION = 'documents.collections.fields.description';
const SAVE = { name: 'documents.collections.dialog.save' };

const COLLECTION: Collection = {
  id: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  name: 'Contracts',
  description: null,
  access: 'Manager',
  createdAt: '2026-11-29T10:00:00+00:00',
  updatedAt: '2026-11-29T10:00:00+00:00',
  version: 812,
};

async function renderDialog(
  data: CollectionDialogData,
  save: () => Promise<Collection> = () => Promise.resolve(COLLECTION),
) {
  const facade = { create: vi.fn(save), update: vi.fn(save) };
  const dialogRef = { close: vi.fn() };
  await render(CollectionDialogComponent, {
    providers: [
      provideTranslateService(),
      { provide: MAT_DIALOG_DATA, useValue: data },
      { provide: MatDialogRef, useValue: dialogRef },
      { provide: CollectionsFacade, useValue: facade },
    ],
  });
  return { facade, dialogRef };
}

function type(label: string, value: string): void {
  fireEvent.input(screen.getByLabelText(label), { target: { value } });
}

describe('CollectionDialogComponent', () => {
  it('creates a collection with the trimmed texts and closes', async () => {
    const { facade, dialogRef } = await renderDialog(null);

    type(NAME, '  Contracts ');
    type(DESCRIPTION, '   ');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() => expect(dialogRef.close).toHaveBeenCalled());
    expect(facade.create).toHaveBeenCalledWith({
      name: 'Contracts',
      description: null,
    });
  });

  it('edits the collection it was opened with', async () => {
    const { facade } = await renderDialog(COLLECTION);

    expect(screen.getByLabelText<HTMLInputElement>(NAME).value).toBe(
      'Contracts',
    );
    type(DESCRIPTION, 'Signed');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(facade.update).toHaveBeenCalledWith(COLLECTION, {
        name: 'Contracts',
        description: 'Signed',
      }),
    );
  });

  it('shows the missing name without saving', async () => {
    const { facade } = await renderDialog(null);

    fireEvent.click(screen.getByRole('button', SAVE));

    expect(
      await screen.findByText('documents.collections.validation.nameRequired'),
    ).toBeTruthy();
    expect(facade.create).not.toHaveBeenCalled();
  });

  it('stays open when the backend refuses the collection', async () => {
    const { dialogRef } = await renderDialog(null, () =>
      Promise.reject(new Error('conflict')),
    );

    type(NAME, 'Contracts');
    fireEvent.click(screen.getByRole('button', SAVE));

    await vi.waitFor(() =>
      expect(screen.getByRole('button', SAVE).hasAttribute('disabled')).toBe(
        false,
      ),
    );
    expect(dialogRef.close).not.toHaveBeenCalled();
  });
});
