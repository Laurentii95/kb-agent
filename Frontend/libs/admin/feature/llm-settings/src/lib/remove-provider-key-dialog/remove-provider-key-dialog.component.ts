import { Component, Inject } from '@angular/core';
import { MatButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogActions,
  MatDialogClose,
  MatDialogContent,
  MatDialogTitle,
} from '@angular/material/dialog';
import { TranslatePipe } from '@ngx-translate/core';
import { LlmProvider } from '#kb-agent/admin/data-access/llm-settings';

/**
 * Asks to confirm the removal of the API key of a provider; it closes with `true` when the user confirms.
 */
@Component({
  selector: 'kb-remove-provider-key-dialog',
  imports: [
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './remove-provider-key-dialog.component.html',
})
export class RemoveProviderKeyDialogComponent {
  constructor(
    @Inject(MAT_DIALOG_DATA) protected readonly provider: LlmProvider,
  ) {}
}
