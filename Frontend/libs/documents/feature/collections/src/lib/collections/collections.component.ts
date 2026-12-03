import { DatePipe } from '@angular/common';
import { Component, OnInit } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatCard, MatCardContent } from '@angular/material/card';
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
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import { collectionDocumentsPath } from '#kb-agent/documents/feature/collections/routing';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { BadgeComponent } from '#kb-agent/shared/ui/badge';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { ACCESS_BADGES, AccessBadge } from '../access-badge';
import { CollectionActionsService } from '../collection-actions.service';
import { CollectionDetailsSheetService } from '../collection-details/collection-details-sheet.service';

const PAGE_SIZES = [10, 20, 50] as const;
const NAME_COLUMN = 'name';
const DESCENDING = 'desc';
const ROW_CONTROLS = 'a, button';

/**
 * The collections page: the collections the user has a grant on, searched by name, sorted and paged, with the access
 * of the user and the date of their last change, their creation, edit and deletion, and a link to the documents of
 * each one. Clicking a row shows the details of its collection in a side sheet, kept in the URL.
 */
@Component({
  selector: 'kb-collections',
  imports: [
    BadgeComponent,
    DatePipe,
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
  providers: [CollectionDetailsSheetService],
})
export class CollectionsComponent implements OnInit {
  protected readonly collections = this._collectionsFacade.collections;
  protected readonly totalCount = this._collectionsFacade.totalCount;
  protected readonly query = this._collectionsFacade.query;
  protected readonly loading = this._collectionsFacade.loading;
  protected readonly language = this._preferencesFacade.language;
  protected readonly columns = [
    NAME_COLUMN,
    'description',
    'access',
    'updated',
    'actions',
  ];
  protected readonly nameColumn = NAME_COLUMN;
  protected readonly pageSizes = PAGE_SIZES;

  constructor(
    private readonly _collectionsFacade: CollectionsFacade,
    private readonly _collectionActionsService: CollectionActionsService,
    private readonly _preferencesFacade: PreferencesFacade,
    private readonly _collectionDetailsSheetService: CollectionDetailsSheetService,
  ) {}

  public ngOnInit(): void {
    void this._load({});
  }

  protected documentsPath(collection: Collection): string {
    return collectionDocumentsPath(collection.id);
  }

  protected accessBadge(collection: Collection): AccessBadge {
    return ACCESS_BADGES[collection.access];
  }

  protected showDetails(collection: Collection): void {
    this._collectionDetailsSheetService.show(collection.id);
  }

  protected showDetailsOfRow(event: MouseEvent, collection: Collection): void {
    const target = event.target;
    if (target instanceof Element && target.closest(ROW_CONTROLS) !== null) {
      return;
    }
    this._collectionDetailsSheetService.show(collection.id);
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
    this._collectionActionsService.create();
  }

  protected edit(collection: Collection): void {
    this._collectionActionsService.edit(collection);
  }

  protected async delete(collection: Collection): Promise<void> {
    await this._collectionActionsService.delete(collection);
  }

  private _load(
    changes: Partial<ReturnType<CollectionsFacade['query']>>,
  ): Promise<void> {
    return this._collectionsFacade
      .search({ ...this._collectionsFacade.query(), ...changes })
      .catch(() => undefined);
  }
}
