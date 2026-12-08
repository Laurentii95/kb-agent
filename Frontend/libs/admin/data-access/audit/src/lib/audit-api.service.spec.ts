import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting,
} from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuditApiService } from './audit-api.service';
import {
  AuditEventResponse,
  SearchAuditEventsRequest,
} from './schemas/search-audit-events.schema';

const SEARCH_PATH = '/api/internal/admin/audit-events/search';

const EVENT: AuditEventResponse = {
  id: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a',
  actorType: 'User',
  actorEmail: 'anna@example.com',
  action: 'CollectionCreated',
  entityType: 'Collection',
  entityId: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7b',
  occurredAt: '2026-12-08T10:00:00+00:00',
};

describe('AuditApiService', () => {
  let api: AuditApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(AuditApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('searches with the filters in the body and the page in the query string', async () => {
    const filters: SearchAuditEventsRequest = {
      action: ['CollectionCreated'],
      occurredFrom: '2026-12-01T00:00:00Z',
      occurredTo: '2026-12-09T00:00:00Z',
      search: 'anna',
    };
    const page = api.searchAuditEvents(filters, {
      offset: 20,
      limit: 10,
      sort: 'OccurredAtAsc',
    });
    const request = http.expectOne(
      (candidate) =>
        candidate.method === 'POST' && candidate.url === SEARCH_PATH,
    );
    request.flush({ items: [EVENT], totalCount: 1, offset: 20, limit: 10 });

    expect(request.request.body).toEqual(filters);
    expect(request.request.params.get('offset')).toBe('20');
    expect(request.request.params.get('limit')).toBe('10');
    expect(request.request.params.get('sort')).toBe('OccurredAtAsc');
    await expect(page).resolves.toEqual({
      items: [EVENT],
      totalCount: 1,
      offset: 20,
      limit: 10,
    });
  });

  it('rejects an event with an unknown action', async () => {
    const page = api.searchAuditEvents(
      { action: null, occurredFrom: null, occurredTo: null, search: null },
      { offset: 0, limit: 20, sort: 'OccurredAtDesc' },
    );
    http
      .expectOne(`${SEARCH_PATH}?offset=0&limit=20&sort=OccurredAtDesc`)
      .flush({
        items: [{ ...EVENT, action: 'Unknown' }],
        totalCount: 1,
        offset: 0,
        limit: 20,
      });

    await expect(page).rejects.toBeTruthy();
  });
});
