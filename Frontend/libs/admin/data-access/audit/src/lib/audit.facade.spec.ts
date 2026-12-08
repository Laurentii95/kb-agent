import { TestBed } from '@angular/core/testing';
import { AuditApiService } from './audit-api.service';
import { AuditEvent, AuditFacade, DEFAULT_AUDIT_QUERY } from './audit.facade';

const EVENT: AuditEvent = {
  id: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7a',
  actorType: 'System',
  actorEmail: null,
  action: 'DocumentDeleted',
  entityType: 'Document',
  entityId: '0193c5c2-5d4e-7c3a-9a1b-2f3e4d5c6b7b',
  occurredAt: '2026-12-08T10:00:00+00:00',
};

type AuditApi = Pick<AuditApiService, 'searchAuditEvents'>;

function fakeApi(events: AuditEvent[]) {
  return {
    searchAuditEvents: vi.fn<AuditApi['searchAuditEvents']>((_request, page) =>
      Promise.resolve({
        items: events,
        totalCount: events.length,
        offset: page.offset,
        limit: page.limit,
      }),
    ),
  } satisfies AuditApi;
}

function createFacade(api: AuditApi): AuditFacade {
  TestBed.configureTestingModule({
    providers: [{ provide: AuditApiService, useValue: api }],
  });
  return TestBed.inject(AuditFacade);
}

describe('AuditFacade', () => {
  it('loads the page of a search, sending only the filters that are set', async () => {
    const api = fakeApi([EVENT]);
    const facade = createFacade(api);

    await facade.search({ ...DEFAULT_AUDIT_QUERY, search: '  anna ' });

    expect(api.searchAuditEvents).toHaveBeenCalledWith(
      { action: null, occurredFrom: null, occurredTo: null, search: 'anna' },
      { offset: 0, limit: 20, sort: 'OccurredAtDesc' },
    );
    expect(facade.events()).toEqual([EVENT]);
    expect(facade.totalCount()).toBe(1);
    expect(facade.loading()).toBe(false);
  });

  it('searches from the start of the first day to the end of the last day', async () => {
    const api = fakeApi([]);
    const facade = createFacade(api);

    await facade.search({
      ...DEFAULT_AUDIT_QUERY,
      actions: ['DocumentDeleted'],
      firstDay: new Date(2026, 11, 1, 15, 30),
      lastDay: new Date(2026, 11, 8, 9, 0),
    });

    expect(api.searchAuditEvents).toHaveBeenCalledWith(
      {
        action: ['DocumentDeleted'],
        occurredFrom: new Date(2026, 11, 1).toISOString(),
        occurredTo: new Date(2026, 11, 9).toISOString(),
        search: null,
      },
      { offset: 0, limit: 20, sort: 'OccurredAtDesc' },
    );
    expect(facade.query().actions).toEqual(['DocumentDeleted']);
  });

  it('stops loading when the search fails', async () => {
    const api = fakeApi([]);
    api.searchAuditEvents.mockRejectedValueOnce(new Error('offline'));
    const facade = createFacade(api);

    await expect(facade.search(DEFAULT_AUDIT_QUERY)).rejects.toThrow('offline');

    expect(facade.loading()).toBe(false);
  });
});
