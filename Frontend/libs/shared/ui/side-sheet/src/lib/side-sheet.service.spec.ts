import { ESCAPE } from '@angular/cdk/keycodes';
import { TestBed } from '@angular/core/testing';
import { fireEvent, screen } from '@testing-library/angular';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { SideSheetService } from './side-sheet.service';

const LABEL = 'Collection details';

function openSheet() {
  return TestBed.inject(SideSheetService).open<BadgeComponent, null, boolean>(
    BadgeComponent,
    null,
    LABEL,
  );
}

describe('SideSheetService', () => {
  it('shows the component in a dialog with the given name', async () => {
    openSheet();

    expect(await screen.findByRole('dialog', { name: LABEL })).toBeTruthy();
  });

  it('reports the result the sheet closes with', async () => {
    const sheet = openSheet();
    const closed = vi.fn();
    sheet.afterClosed().subscribe(closed);

    sheet.close(true);

    await vi.waitFor(() => expect(closed).toHaveBeenCalledWith(true));
  });

  it('closes when the user presses Escape', async () => {
    const sheet = openSheet();
    const closed = vi.fn();
    sheet.afterClosed().subscribe(closed);

    await screen.findByRole('dialog', { name: LABEL });
    fireEvent.keyDown(document.body, { key: 'Escape', keyCode: ESCAPE });

    await vi.waitFor(() => expect(closed).toHaveBeenCalledWith(undefined));
  });
});
