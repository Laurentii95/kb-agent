import { Component, input, output } from '@angular/core';
import { MatButton } from '@angular/material/button';
import { TranslatePipe } from '@ngx-translate/core';

/**
 * The recovery codes just created, shown only once, until the user confirms they saved them.
 */
@Component({
  selector: 'kb-recovery-codes',
  imports: [MatButton, TranslatePipe],
  templateUrl: './recovery-codes.component.html',
  styleUrl: './recovery-codes.component.scss',
})
export class RecoveryCodesComponent {
  /**
   * The recovery codes to show.
   */
  public readonly codes = input.required<readonly string[]>();

  /**
   * Emits when the user confirms they saved the codes.
   */
  public readonly saved = output();
}
