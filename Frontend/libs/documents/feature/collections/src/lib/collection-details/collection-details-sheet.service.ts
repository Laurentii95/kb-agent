import { Injectable, OnDestroy } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatDialogRef } from '@angular/material/dialog';
import { ActivatedRoute, Router } from '@angular/router';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import {
  COLLECTION_DETAILS_PARAM,
  collectionDetailsIdFrom,
  collectionDocumentsPath,
} from '#kb-agent/documents/feature/collections/routing';
import { SideSheetService } from '#kb-agent/shared/ui/side-sheet';
import {
  CollectionDetailsComponent,
  CollectionDetailsResult,
  OPEN_COLLECTION,
} from './collection-details.component';

/**
 * Shows the details of a collection in a side sheet, kept in sync with the query string of the page that provides
 * it: the sheet opens when the parameter names a collection, also on a shared link, and closes with the parameter.
 * Opening the page of the collection from the sheet navigates to it.
 */
@Injectable()
export class CollectionDetailsSheetService implements OnDestroy {
  private _detailsId: string | null = null;
  private _sheet: MatDialogRef<
    CollectionDetailsComponent,
    CollectionDetailsResult
  > | null = null;

  constructor(
    private readonly _sideSheetService: SideSheetService,
    private readonly _collectionsFacade: CollectionsFacade,
    private readonly _route: ActivatedRoute,
    private readonly _router: Router,
  ) {
    this._route.queryParamMap
      .pipe(takeUntilDestroyed())
      .subscribe(
        (params) => void this._showDetailsOf(collectionDetailsIdFrom(params)),
      );
  }

  /**
   * Shows the details of a collection, adding it to the query string.
   *
   * @param collectionId The collection.
   */
  public show(collectionId: string): void {
    this._navigateToDetails(collectionId);
  }

  public ngOnDestroy(): void {
    this._detailsId = null;
    this._sheet?.close();
  }

  private _navigateToDetails(collectionId: string | null): void {
    void this._router.navigate([], {
      relativeTo: this._route,
      queryParams: { [COLLECTION_DETAILS_PARAM]: collectionId },
      queryParamsHandling: 'merge',
      replaceUrl: collectionId === null,
    });
  }

  private async _showDetailsOf(collectionId: string | null): Promise<void> {
    if (collectionId === this._detailsId) {
      return;
    }
    this._detailsId = collectionId;
    this._sheet?.close();
    this._sheet = null;
    if (collectionId === null) {
      return;
    }
    const collection = await this._findCollection(collectionId);
    if (this._detailsId !== collectionId) {
      return;
    }
    if (collection === null) {
      this._detailsId = null;
      this._navigateToDetails(null);
      return;
    }
    this._openDetails(collection);
  }

  private _openDetails(collection: Collection): void {
    const sheet = this._sideSheetService.open<
      CollectionDetailsComponent,
      Collection,
      CollectionDetailsResult
    >(CollectionDetailsComponent, collection, collection.name);
    this._sheet = sheet;
    sheet
      .afterClosed()
      .subscribe((result) => this._detailsClosed(collection.id, result));
  }

  private _findCollection(collectionId: string): Promise<Collection | null> {
    const listed = this._collectionsFacade
      .collections()
      .find((collection) => collection.id === collectionId);
    return listed === undefined
      ? this._collectionsFacade.read(collectionId).catch(() => null)
      : Promise.resolve(listed);
  }

  private _detailsClosed(
    collectionId: string,
    result: CollectionDetailsResult | undefined,
  ): void {
    if (this._detailsId !== collectionId) {
      return;
    }
    this._detailsId = null;
    this._sheet = null;
    if (result === OPEN_COLLECTION) {
      void this._router.navigateByUrl(collectionDocumentsPath(collectionId));
      return;
    }
    this._navigateToDetails(null);
  }
}
