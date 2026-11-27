import { computed, Injectable, Signal, signal } from '@angular/core';
import { defer, finalize, Observable } from 'rxjs';

/**
 * The HTTP requests in progress, so the UI can show that it is working.
 */
@Injectable({ providedIn: 'root' })
export class HttpActivityFacade {
  /**
   * Whether at least one request is in progress.
   */
  public readonly busy: Signal<boolean>;

  private readonly _pending = signal(0);

  constructor() {
    this.busy = computed(() => this._pending() > 0);
  }

  /**
   * Counts a request as pending from its start until it completes, fails or is cancelled.
   *
   * @param request The request to follow.
   * @returns The same request.
   */
  public track<T>(request: Observable<T>): Observable<T> {
    return defer(() => {
      this._pending.update((pending) => pending + 1);
      return request.pipe(
        finalize(() => this._pending.update((pending) => pending - 1)),
      );
    });
  }
}
