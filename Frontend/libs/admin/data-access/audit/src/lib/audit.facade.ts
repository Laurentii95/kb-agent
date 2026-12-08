import { Injectable, Signal, signal } from '@angular/core';
import { AuditApiService } from './audit-api.service';
import {
  AuditAction,
  AuditEventResponse,
  AuditEventSort,
} from './schemas/search-audit-events.schema';

/**
 * An event of the audit trail of the current tenant.
 */
export type AuditEvent = AuditEventResponse;

/**
 * The search the audit trail shows: a text the addresses of the actors contain, the actions, the first and the last
 * day of the events, the page and the sort order.
 */
export interface AuditQuery {
  search: string;
  actions: readonly AuditAction[];
  firstDay: Date | null;
  lastDay: Date | null;
  offset: number;
  limit: number;
  sort: AuditEventSort;
}

/**
 * The search shown before the user changes it: every event, newest first, first page.
 */
export const DEFAULT_AUDIT_QUERY: AuditQuery = {
  search: '',
  actions: [],
  firstDay: null,
  lastDay: null,
  offset: 0,
  limit: 20,
  sort: 'OccurredAtDesc',
};

/**
 * The audit trail of the current tenant: the page of the current search.
 */
@Injectable({ providedIn: 'root' })
export class AuditFacade {
  /**
   * The events of the current page.
   */
  public readonly events: Signal<readonly AuditEvent[]>;

  /**
   * The number of events found by the current search, on every page.
   */
  public readonly totalCount: Signal<number>;

  /**
   * The current search.
   */
  public readonly query: Signal<AuditQuery>;

  /**
   * Whether a page is being loaded.
   */
  public readonly loading: Signal<boolean>;

  private readonly _events = signal<readonly AuditEvent[]>([]);
  private readonly _totalCount = signal(0);
  private readonly _query = signal<AuditQuery>(DEFAULT_AUDIT_QUERY);
  private readonly _loading = signal(false);

  constructor(private readonly _auditApiService: AuditApiService) {
    this.events = this._events.asReadonly();
    this.totalCount = this._totalCount.asReadonly();
    this.query = this._query.asReadonly();
    this.loading = this._loading.asReadonly();
  }

  /**
   * Loads the page of a search; the days are local to the user, from the start of the first one to the end of the
   * last one.
   *
   * @param query The search, its page and its sort order.
   * @returns Resolves when the page is loaded.
   */
  public async search(query: AuditQuery): Promise<void> {
    this._query.set(query);
    this._loading.set(true);
    try {
      const { search, actions, firstDay, lastDay, ...page } = query;
      const trimmed = search.trim();
      const result = await this._auditApiService.searchAuditEvents(
        {
          action: actions.length === 0 ? null : [...actions],
          occurredFrom: firstDay === null ? null : startOf(firstDay),
          occurredTo: lastDay === null ? null : startOf(dayAfter(lastDay)),
          search: trimmed === '' ? null : trimmed,
        },
        page,
      );
      this._events.set(result.items);
      this._totalCount.set(result.totalCount);
    } finally {
      this._loading.set(false);
    }
  }
}

function startOf(day: Date): string {
  return new Date(
    day.getFullYear(),
    day.getMonth(),
    day.getDate(),
  ).toISOString();
}

function dayAfter(day: Date): Date {
  return new Date(day.getFullYear(), day.getMonth(), day.getDate() + 1);
}
