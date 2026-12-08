import { CurrencyPipe } from '@angular/common';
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
import { ChatCostConfirmation } from '#kb-agent/chat/data-access/chat';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';

/**
 * Asks to confirm the estimated cost of a question before the assistant goes on; it closes with `true` when the user
 * confirms.
 */
@Component({
  selector: 'kb-cost-confirmation-dialog',
  imports: [
    CurrencyPipe,
    MatButton,
    MatDialogActions,
    MatDialogClose,
    MatDialogContent,
    MatDialogTitle,
    TranslatePipe,
  ],
  templateUrl: './cost-confirmation-dialog.component.html',
  styleUrl: './cost-confirmation-dialog.component.scss',
})
export class CostConfirmationDialogComponent {
  protected readonly language = this._preferencesFacade.language;

  constructor(
    @Inject(MAT_DIALOG_DATA)
    protected readonly confirmation: ChatCostConfirmation,
    private readonly _preferencesFacade: PreferencesFacade,
  ) {}
}
