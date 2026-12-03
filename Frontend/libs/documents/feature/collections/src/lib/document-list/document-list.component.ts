import { Component, computed, input, OnDestroy, OnInit } from '@angular/core';
import { MatButton, MatIconButton } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatInput } from '@angular/material/input';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatProgressBar } from '@angular/material/progress-bar';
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
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import {
  CollectionDocument,
  DocumentFormat,
  DocumentsFacade,
  DocumentsQuery,
} from '#kb-agent/documents/data-access/documents';
import { DocumentStatusComponent } from '#kb-agent/documents/ui/documents';
import { DeleteDocumentDialogComponent } from '../delete-document-dialog/delete-document-dialog.component';
import { RenameDocumentDialogComponent } from '../rename-document-dialog/rename-document-dialog.component';
import { DocumentSize, documentSize } from './document-size';
import { DocumentStatusView, documentStatusView } from './document-status-view';

const PAGE_SIZES = [10, 20, 50] as const;
const NAME_COLUMN = 'name';
const ASCENDING = 'asc';
const DESCENDING = 'desc';
const ACCEPTED_FILES = '.pdf,.docx,.txt,.md';
const FORMAT_ICONS: Record<DocumentFormat, string> = {
  Pdf: 'picture_as_pdf',
  Docx: 'description',
  Text: 'article',
  Markdown: 'markdown',
};

/**
 * The documents of a collection, searched by name, sorted and paged, with the progress of their ingestion, and their
 * upload, renaming and deletion when the user may edit them. The progress is followed while the list is shown.
 */
@Component({
  selector: 'kb-document-list',
  imports: [
    DocumentStatusComponent,
    MatButton,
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
    MatProgressBar,
    MatRow,
    MatRowDef,
    MatSort,
    MatSortHeader,
    MatTable,
    MatTooltip,
    TranslatePipe,
  ],
  templateUrl: './document-list.component.html',
  styleUrl: './document-list.component.scss',
})
export class DocumentListComponent implements OnInit, OnDestroy {
  /**
   * The collection whose documents are listed.
   */
  public readonly collectionId = input.required<string>();

  /**
   * Whether the user may upload, rename and delete the documents of the collection.
   */
  public readonly canEdit = input(false);

  protected readonly documents = this._documentsFacade.documents;
  protected readonly totalCount = this._documentsFacade.totalCount;
  protected readonly query = this._documentsFacade.query;
  protected readonly loading = this._documentsFacade.loading;
  protected readonly uploading = this._documentsFacade.uploading;
  protected readonly sortActive = computed(() =>
    this._documentsFacade.query().sort.startsWith('Name') ? NAME_COLUMN : '',
  );
  protected readonly sortDirection = computed(() => {
    switch (this._documentsFacade.query().sort) {
      case 'NameAsc':
        return ASCENDING;
      case 'NameDesc':
        return DESCENDING;
      default:
        return '';
    }
  });
  protected readonly columns = [
    NAME_COLUMN,
    'format',
    'size',
    'status',
    'actions',
  ];
  protected readonly nameColumn = NAME_COLUMN;
  protected readonly pageSizes = PAGE_SIZES;
  protected readonly acceptedFiles = ACCEPTED_FILES;

  private readonly _collectionId = this.collectionId;

  constructor(
    private readonly _documentsFacade: DocumentsFacade,
    private readonly _dialog: MatDialog,
  ) {}

  public ngOnInit(): void {
    void this._documentsFacade
      .open(this._collectionId())
      .catch(() => undefined);
  }

  public ngOnDestroy(): void {
    void this._documentsFacade.close().catch(() => undefined);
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
    void this._load({ sort: this._sortOf(sort), offset: 0 });
  }

  protected async upload(input: HTMLInputElement): Promise<void> {
    const file = input.files?.[0] ?? null;
    input.value = '';
    if (file !== null) {
      await this._documentsFacade.upload(file).catch(() => undefined);
    }
  }

  protected formatIcon(document: CollectionDocument): string {
    return FORMAT_ICONS[document.format];
  }

  protected sizeOf(document: CollectionDocument): DocumentSize {
    return documentSize(document.sizeBytes);
  }

  protected statusOf(document: CollectionDocument): DocumentStatusView {
    return documentStatusView(document);
  }

  protected rename(document: CollectionDocument): void {
    this._dialog.open(RenameDocumentDialogComponent, { data: document });
  }

  protected async delete(document: CollectionDocument): Promise<void> {
    const confirmed: unknown = await firstValueFrom(
      this._dialog
        .open(DeleteDocumentDialogComponent, { data: document })
        .afterClosed(),
    );
    if (confirmed === true) {
      await this._documentsFacade.delete(document).catch(() => undefined);
    }
  }

  private _sortOf(sort: Sort): DocumentsQuery['sort'] {
    switch (sort.direction) {
      case ASCENDING:
        return 'NameAsc';
      case DESCENDING:
        return 'NameDesc';
      default:
        return 'CreatedAtDesc';
    }
  }

  private _load(changes: Partial<DocumentsQuery>): Promise<void> {
    return this._documentsFacade
      .search({ ...this._documentsFacade.query(), ...changes })
      .catch(() => undefined);
  }
}
