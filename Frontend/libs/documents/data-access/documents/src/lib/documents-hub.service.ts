import { Injectable } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
} from '@microsoft/signalr';
import {
  DOCUMENT_STATUS_CHANGED_MESSAGE,
  DocumentStatusChangedMessage,
} from './schemas/document-status-changed.schema';

const DOCUMENTS_HUB_PATH = '/api/internal/hubs/documents';
const STATUS_CHANGED = 'DocumentStatusChanged';
const WATCH_COLLECTION = 'WatchCollection';
const UNWATCH_COLLECTION = 'UnwatchCollection';

/**
 * Receives the status changes of the documents of one watched collection from the backend documents hub.
 */
@Injectable({ providedIn: 'root' })
export class DocumentsHubService {
  private _connection: HubConnection | null = null;
  private _started: Promise<void> | null = null;
  private _collectionId: string | null = null;
  private _listener: ((change: DocumentStatusChangedMessage) => void) | null =
    null;

  /**
   * Watches a collection instead of the one watched before, connecting to the hub when needed.
   *
   * @param collectionId The collection to watch.
   * @param listener Receives every status change of a document of the collection.
   * @returns Resolves when the hub delivers the changes; rejects when the hub cannot be reached or refuses the collection.
   */
  public async watch(
    collectionId: string,
    listener: (change: DocumentStatusChangedMessage) => void,
  ): Promise<void> {
    const connection = await this._connect();
    await this._leave(connection);
    this._collectionId = collectionId;
    this._listener = listener;
    await connection.invoke(WATCH_COLLECTION, collectionId);
  }

  /**
   * Stops watching the watched collection, if any.
   *
   * @returns Resolves when the hub no longer delivers its changes.
   */
  public async unwatch(): Promise<void> {
    const collectionId = this._collectionId;
    this._collectionId = null;
    this._listener = null;
    if (
      collectionId !== null &&
      this._connection?.state === HubConnectionState.Connected
    ) {
      await this._connection.invoke(UNWATCH_COLLECTION, collectionId);
    }
  }

  private async _connect(): Promise<HubConnection> {
    const connection = this._connection ?? this._createConnection();
    if (connection.state === HubConnectionState.Disconnected) {
      this._started = connection.start();
    }
    await this._started;
    return connection;
  }

  private _createConnection(): HubConnection {
    const connection = new HubConnectionBuilder()
      .withUrl(DOCUMENTS_HUB_PATH)
      .withAutomaticReconnect()
      .build();
    connection.on(STATUS_CHANGED, (message: unknown) => this._receive(message));
    connection.onreconnected(() => void this._rejoin(connection));
    this._connection = connection;
    return connection;
  }

  private async _leave(connection: HubConnection): Promise<void> {
    if (this._collectionId !== null) {
      await connection.invoke(UNWATCH_COLLECTION, this._collectionId);
    }
  }

  private async _rejoin(connection: HubConnection): Promise<void> {
    if (this._collectionId !== null) {
      await connection.invoke(WATCH_COLLECTION, this._collectionId);
    }
  }

  private _receive(message: unknown): void {
    const change = DOCUMENT_STATUS_CHANGED_MESSAGE.parse(message);
    if (change.collectionId === this._collectionId) {
      this._listener?.(change);
    }
  }
}
