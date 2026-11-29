import { Component, OnInit } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatCard, MatCardContent } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatSort, MatSortHeader, Sort } from '@angular/material/sort';
import {
  MatCell,
  MatCellDef,
  MatColumnDef,
  MatHeaderCell,
  MatHeaderCellDef,
  MatHeaderRow,
  MatHeaderRowDef,
  MatRow,
  MatRowDef,
  MatTable,
} from '@angular/material/table';
import { MatTooltip } from '@angular/material/tooltip';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import { collectionDocumentsPath } from '#kb-agent/documents/feature/collections/routing';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import {
  CollectionDialogComponent,
  CollectionDialogData,
} from '../collection-dialog/collection-dialog.component';
import { DeleteCollectionDialogComponent } from '../delete-collection-dialog/delete-collection-dialog.component';

const PAGE_SIZES = [10, 20, 50] as const;
const NAME_COLUMN = 'name';
const DESCENDING = 'desc';

/**
 * The collections page: the collections the user has a grant on, searched by name, sorted and paged, with their
 * creation, edit and deletion, and a link to the documents of each one.
 */
@Component({
  selector: 'kb-collections',
  imports: [
    MatButton,
    MatCard,
    MatCardContent,
    MatCell,
    MatCellDef,
    MatColumnDef,
    MatFormField,
    MatHeaderCell,
    MatHeaderCellDef,
    MatHeaderRow,
    MatHeaderRowDef,
    MatIcon,
    MatIconButton,
    MatInput,
    MatLabel,
    MatPaginator,
    MatPrefix,
    MatRow,
    MatRowDef,
    MatSort,
    MatSortHeader,
    MatTable,
    MatTooltip,
    PageHeaderComponent,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './collections.component.html',
  styleUrl: './collections.component.scss',
})
export class CollectionsComponent implements OnInit {
  protected readonly collections = this._collectionsFacade.collections;
  protected readonly totalCount = this._collectionsFacade.totalCount;
  protected readonly query = this._collectionsFacade.query;
  protected readonly loading = this._collectionsFacade.loading;
  protected readonly columns = [
    NAME_COLUMN,
    'description',
    'access',
    'actions',
  ];
  protected readonly nameColumn = NAME_COLUMN;
  protected readonly pageSizes = PAGE_SIZES;

  constructor(
    private readonly _collectionsFacade: CollectionsFacade,
    private readonly _dialog: MatDialog,
  ) {}

  public ngOnInit(): void {
    void this._load({});
  }

  protected documentsPath(collection: Collection): string {
    return collectionDocumentsPath(collection.id);
  }

  protected search(event: Event, text: string): void {
    event.preventDefault();
    void this._load({ search: text, offset: 0 });
  }

  protected changePage(page: PageEvent): void {
    void this._load({
      offset: page.pageIndex * page.pageSize,
      limit: page.pageSize,
    });
  }

  protected changeSort(sort: Sort): void {
    void this._load({
      sort: sort.direction === DESCENDING ? 'NameDesc' : 'NameAsc',
      offset: 0,
    });
  }

  protected create(): void {
    this._openEditor(null);
  }

  protected edit(collection: Collection): void {
    this._openEditor(collection);
  }

  protected async delete(collection: Collection): Promise<void> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(DeleteCollectionDialogComponent, { data: collection })
        .afterClosed(),
    );
    if (confirmed === true) {
      await this._collectionsFacade.delete(collection).catch(() => undefined);
    }
  }

  private _openEditor(collection: CollectionDialogData): void {
    this._dialog.open(CollectionDialogComponent, { data: collection });
  }

  private _load(
    changes: Partial<ReturnType<CollectionsFacade['query']>>,
  ): Promise<void> {
    return this._collectionsFacade
      .search({ ...this._collectionsFacade.query(), ...changes })
      .catch(() => undefined);
  }
}
