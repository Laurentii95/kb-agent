import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MAT_DIALOG_DATA, MatDialogRef } from '@angular/material/dialog';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { CommandPaletteComponent } from './command-palette.component';

const MENU = [
  { label: 'admin.workspace', icon: 'workspaces', path: '/' },
  { label: 'admin.members', icon: 'group', path: '/members' },
];

async function renderPalette() {
  const dialogRef = { close: vi.fn() };
  await render(CommandPaletteComponent, {
    providers: [
      provideTranslateService(),
      provideRouter([]),
      { provide: MAT_DIALOG_DATA, useValue: signal(MENU).asReadonly() },
      { provide: MatDialogRef, useValue: dialogRef },
    ],
  });
  const navigateByUrl = vi
    .spyOn(TestBed.inject(Router), 'navigateByUrl')
    .mockResolvedValue(true);
  return { dialogRef, navigateByUrl };
}

function search(text: string): void {
  const input = screen.getByRole('combobox', {
    name: 'shared.shell.commandPalette.search',
  });
  fireEvent.focusIn(input);
  fireEvent.input(input, { target: { value: text } });
}

describe('CommandPaletteComponent', () => {
  it('lists the pages whose name matches the search', async () => {
    await renderPalette();

    search('MEMB');

    const options = await screen.findAllByRole('option');
    expect(options.map((option) => option.textContent?.trim())).toEqual([
      'group admin.members',
    ]);
  });

  it('says when no page matches', async () => {
    await renderPalette();

    search('billing');

    expect(
      await screen.findByText('shared.shell.commandPalette.noResults'),
    ).toBeTruthy();
  });

  it('opens the chosen page and closes', async () => {
    const { dialogRef, navigateByUrl } = await renderPalette();

    search('members');
    fireEvent.click(await screen.findByRole('option', { name: /members/ }));

    await vi.waitFor(() =>
      expect(navigateByUrl).toHaveBeenCalledWith('/members'),
    );
    expect(dialogRef.close).toHaveBeenCalled();
  });
});
