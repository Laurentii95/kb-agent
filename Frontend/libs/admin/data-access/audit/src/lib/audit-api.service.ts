import { Injectable } from '@angular/core';
import { BackendHttpService } from '#kb-agent/shared/data-access/http';
import {
  AuditEventSort,
  SEARCH_AUDIT_EVENTS_RESPONSE,
  SearchAuditEventsRequest,
  SearchAuditEventsResponse,
} from './schemas/search-audit-events.schema';

const AUDIT_ROUTE_GROUP = '/admin/audit-events';

/**
 * The page and the sort order of a search, sent in the query string.
 */
export interface AuditEventsPage {
  offset: number;
  limit: number;
  sort: AuditEventSort;
}

/**
 * Calls the endpoints of the backend audit route group.
 */
@Injectable({ providedIn: 'root' })
export class AuditApiService extends BackendHttpService {
  constructor() {
    super(AUDIT_ROUTE_GROUP);
  }

  /**
   * Searches the audit trail of the current tenant.
   *
   * @param request The filters of the search.
   * @param page The page and the sort order.
   * @returns One page of the events found, with their total number.
   */
  public searchAuditEvents(
    request: SearchAuditEventsRequest,
    page: AuditEventsPage,
  ): Promise<SearchAuditEventsResponse> {
    return this.post('/search', request, SEARCH_AUDIT_EVENTS_RESPONSE, {
      ...page,
    });
  }
}
