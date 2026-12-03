import { Injectable } from '@angular/core';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { TranslateService } from '@ngx-translate/core';

const KEYS = {
  itemsPerPage: 'shared.paginator.itemsPerPage',
  nextPage: 'shared.paginator.nextPage',
  previousPage: 'shared.paginator.previousPage',
  firstPage: 'shared.paginator.firstPage',
  lastPage: 'shared.paginator.lastPage',
  range: 'shared.paginator.range',
  emptyRange: 'shared.paginator.emptyRange',
} as const;

/**
 * Shows the texts of every paginator of the application in the current language.
 */
@Injectable({ providedIn: 'root' })
export class PaginatorTextsService {
  private _translating = false;

  constructor(
    private readonly _paginatorIntl: MatPaginatorIntl,
    private readonly _translateService: TranslateService,
  ) {}

  /**
   * Translates the texts of the paginators now and again on every language change; calling it again has no effect.
   */
  public translate(): void {
    if (this._translating) {
      return;
    }
    this._translating = true;
    this._paginatorIntl.getRangeLabel = (page, pageSize, length) =>
      this._rangeLabel(page, pageSize, length);
    this._translateLabels();
    this._translateService.onLangChange.subscribe(() =>
      this._translateLabels(),
    );
  }

  private _translateLabels(): void {
    this._paginatorIntl.itemsPerPageLabel = this._translate(KEYS.itemsPerPage);
    this._paginatorIntl.nextPageLabel = this._translate(KEYS.nextPage);
    this._paginatorIntl.previousPageLabel = this._translate(KEYS.previousPage);
    this._paginatorIntl.firstPageLabel = this._translate(KEYS.firstPage);
    this._paginatorIntl.lastPageLabel = this._translate(KEYS.lastPage);
    this._paginatorIntl.changes.next();
  }

  private _rangeLabel(page: number, pageSize: number, length: number): string {
    if (length === 0 || pageSize === 0) {
      return this._translate(KEYS.emptyRange, { length });
    }
    const start = page * pageSize;
    const end = Math.min(start + pageSize, length);
    return this._translate(KEYS.range, { start: start + 1, end, length });
  }

  private _translate(key: string, params?: Record<string, number>): string {
    return String(this._translateService.instant(key, params));
  }
}
