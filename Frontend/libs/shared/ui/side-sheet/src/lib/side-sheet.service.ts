import { ComponentType } from '@angular/cdk/portal';
import { Injectable } from '@angular/core';
import { MatDialog, MatDialogRef } from '@angular/material/dialog';

const PANEL_CLASS = 'kb-side-sheet';
const WIDTH = 'min(760px, 100vw)';
const FULL_HEIGHT = '100dvh';
const EDGE = '0';

/**
 * Opens components in a modal side sheet: a full-height panel that slides in from the end edge of the window, over a
 * backdrop, closed with `Esc`, the backdrop or the component itself.
 */
@Injectable({ providedIn: 'root' })
export class SideSheetService {
  constructor(private readonly _dialog: MatDialog) {}

  /**
   * Opens a component in a side sheet.
   *
   * @param component The component shown in the sheet; it reads `data` through `MAT_DIALOG_DATA`.
   * @param data The data passed to the component.
   * @param label The accessible name of the sheet.
   * @returns The reference of the sheet, which closes it and reports its result.
   */
  public open<TComponent, TData, TResult>(
    component: ComponentType<TComponent>,
    data: TData,
    label: string,
  ): MatDialogRef<TComponent, TResult> {
    return this._dialog.open<TComponent, TData, TResult>(component, {
      data,
      ariaLabel: label,
      panelClass: PANEL_CLASS,
      width: WIDTH,
      maxWidth: '100vw',
      height: FULL_HEIGHT,
      maxHeight: FULL_HEIGHT,
      position: { top: EDGE, right: EDGE },
    });
  }
}
