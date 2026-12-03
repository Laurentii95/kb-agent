import { Component, computed, OnInit, Signal, signal } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import { ActivatedRoute } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import {
  Collection,
  CollectionsFacade,
} from '#kb-agent/documents/data-access/collections';
import { COLLECTION_ID_PARAM } from '#kb-agent/documents/feature/collections/routing';
import { PageHeaderComponent } from '#kb-agent/shared/ui/page-header';
import { DocumentListComponent } from '../document-list/document-list.component';

/**
 * The page of a collection: its name and description, and the list of its documents, which the contributors and the
 * managers of the collection can also upload, rename and delete.
 */
@Component({
  selector: 'kb-collection-documents',
  imports: [
    DocumentListComponent,
    MatCard,
    MatCardContent,
    PageHeaderComponent,
    TranslatePipe,
  ],
  templateUrl: './collection-documents.component.html',
})
export class CollectionDocumentsComponent implements OnInit {
  protected readonly collectionId: string;
  protected readonly collection: Signal<Collection | null>;
  protected readonly canEdit = computed(
    () => (this._collection()?.access ?? 'Viewer') !== 'Viewer',
  );

  private readonly _collection = signal<Collection | null>(null);

  constructor(
    private readonly _route: ActivatedRoute,
    private readonly _collectionsFacade: CollectionsFacade,
  ) {
    this.collectionId =
      this._route.snapshot.paramMap.get(COLLECTION_ID_PARAM) ?? '';
    this.collection = this._collection.asReadonly();
  }

  public ngOnInit(): void {
    void this._collectionsFacade.read(this.collectionId).then(
      (collection) => this._collection.set(collection),
      () => undefined,
    );
  }
}
