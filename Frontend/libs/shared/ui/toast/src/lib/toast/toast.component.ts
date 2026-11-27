import { Component, Inject } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import {
  MAT_SNACK_BAR_DATA,
  MatSnackBarAction,
  MatSnackBarActions,
  MatSnackBarLabel,
  MatSnackBarRef,
} from '@angular/material/snack-bar';
import { ToastData } from './toast-data';

/**
 * The content of a toast: an error message with a close button, above a bar that empties until the toast closes.
 */
@Component({
  imports: [
    MatIcon,
    MatIconButton,
    MatSnackBarAction,
    MatSnackBarActions,
    MatSnackBarLabel,
  ],
  selector: 'kb-toast',
  styleUrl: './toast.component.scss',
  templateUrl: './toast.component.html',
})
export class ToastComponent {
  constructor(
    @Inject(MAT_SNACK_BAR_DATA) protected readonly data: ToastData,
    private readonly _snackBarRef: MatSnackBarRef<ToastComponent>,
  ) {}

  protected close(): void {
    this._snackBarRef.dismiss();
  }
}
