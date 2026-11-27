import { Component, computed, Inject, Signal, signal } from '@angular/core';
import {
  MatAutocomplete,
  MatAutocompleteTrigger,
} from '@angular/material/autocomplete';
import { MatOption, MatOptionSelectionChange } from '@angular/material/core';
import {
  MAT_DIALOG_DATA,
  MatDialogContent,
  MatDialogRef,
} from '@angular/material/dialog';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { Router } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { MenuItem } from '../menu-item';

/**
 * The command palette: searches the pages of the menu by name and opens the chosen one.
 */
@Component({
  imports: [
    MatAutocomplete,
    MatAutocompleteTrigger,
    MatDialogContent,
    MatFormField,
    MatIcon,
    MatInput,
    MatLabel,
    MatOption,
    MatPrefix,
    TranslatePipe,
  ],
  selector: 'kb-command-palette',
  styleUrl: './command-palette.component.scss',
  templateUrl: './command-palette.component.html',
})
export class CommandPaletteComponent {
  protected readonly query;
  protected readonly matches = computed(() => this._matching());

  private readonly _query = signal('');

  constructor(
    @Inject(MAT_DIALOG_DATA)
    private readonly _items: Signal<readonly MenuItem[]>,
    private readonly _dialogRef: MatDialogRef<CommandPaletteComponent>,
    private readonly _router: Router,
    private readonly _translateService: TranslateService,
  ) {
    this.query = this._query;
  }

  protected async open(
    item: MenuItem,
    event: MatOptionSelectionChange<string>,
  ): Promise<void> {
    if (!event.isUserInput) {
      return;
    }
    this._dialogRef.close();
    await this._router.navigateByUrl(item.path);
  }

  private _matching(): readonly MenuItem[] {
    const query = this._query().trim().toLocaleLowerCase();
    return this._items().filter((item) =>
      String(this._translateService.instant(item.label))
        .toLocaleLowerCase()
        .includes(query),
    );
  }
}
