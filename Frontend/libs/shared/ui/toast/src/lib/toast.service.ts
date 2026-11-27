import { Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ToastComponent } from './toast/toast.component';
import { ToastData } from './toast/toast-data';

const TOAST_DURATION_MS = 5000;
const ERROR_TOAST_CLASS = 'kb-toast-error';

/**
 * Shows short messages in toasts at the top right of the screen, which close by themselves after a few seconds.
 */
@Injectable({ providedIn: 'root' })
export class ToastService {
  constructor(private readonly _snackBar: MatSnackBar) {}

  /**
   * Shows an error message.
   *
   * @param message The message, already translated.
   * @param closeLabel The accessible label of the close button, already translated.
   */
  public showError(message: string, closeLabel: string): void {
    this._snackBar.openFromComponent<ToastComponent, ToastData>(
      ToastComponent,
      {
        data: { message, closeLabel, durationMs: TOAST_DURATION_MS },
        duration: TOAST_DURATION_MS,
        horizontalPosition: 'end',
        verticalPosition: 'top',
        politeness: 'assertive',
        panelClass: ERROR_TOAST_CLASS,
      },
    );
  }
}
