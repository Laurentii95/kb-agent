import { DatePipe } from '@angular/common';
import { Component, computed, Inject, Signal } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import {
  MAT_DIALOG_DATA,
  MatDialogClose,
  MatDialogRef,
} from '@angular/material/dialog';
import { MatIcon } from '@angular/material/icon';
import { MatTooltip } from '@angular/material/tooltip';
import { TranslatePipe } from '@ngx-translate/core';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { ACCESS_BADGES } from '../access-badge';
import { CollectionActionsService } from '../collection-actions.service';
import { DocumentListComponent } from '../document-list/document-list.component';

/**
 * The result of the details sheet when the user asks to open the page of the collection.
 */
export const OPEN_COLLECTION = 'open';

/**
 * What the details sheet closes with: {@link OPEN_COLLECTION}, or nothing when the user just closes it.
 */
export type CollectionDetailsResult = typeof OPEN_COLLECTION;

/**
 * The details of a collection, shown in a side sheet: its access, description and dates, its documents, and the
 * actions on it.
 */
@Component({
  selector: 'kb-collection-details',
  imports: [
    BadgeComponent,
    DatePipe,
    DocumentListComponent,
    MatButton,
    MatDialogClose,
    MatIcon,
    MatIconButton,
    MatTooltip,
    TranslatePipe,
  ],
  templateUrl: './collection-details.component.html',
  styleUrl: './collection-details.component.scss',
})
export class CollectionDetailsComponent {
  protected readonly collection: Signal<Collection>;
  protected readonly badge = computed(
    () => ACCESS_BADGES[this._current().access],
  );
  protected readonly canManage = computed(
    () => this._current().access === 'Manager',
  );
  protected readonly canEditDocuments = computed(
    () => this._current().access !== 'Viewer',
  );
  protected readonly language = this._preferencesFacade.language;

  private readonly _current = computed(
    () =>
      this._collectionsFacade
        .collections()
        .find((collection) => collection.id === this._collection.id) ??
      this._collection,
  );

  constructor(
    @Inject(MAT_DIALOG_DATA) private readonly _collection: Collection,
    private readonly _sheet: MatDialogRef<
      CollectionDetailsComponent,
      CollectionDetailsResult
    >,
    private readonly _collectionsFacade: CollectionsFacade,
    private readonly _collectionActionsService: CollectionActionsService,
    private readonly _preferencesFacade: PreferencesFacade,
  ) {
    this.collection = this._current;
  }

  protected openPage(): void {
    this._sheet.close(OPEN_COLLECTION);
  }

  protected edit(): void {
    this._collectionActionsService.edit(this._current());
  }

  protected async delete(): Promise<void> {
    if (await this._collectionActionsService.delete(this._current())) {
      this._sheet.close();
    }
  }
}
