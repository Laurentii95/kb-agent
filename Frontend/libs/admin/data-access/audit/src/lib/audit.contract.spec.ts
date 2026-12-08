import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import {
  SEARCH_AUDIT_EVENTS_REQUEST,
  SEARCH_AUDIT_EVENTS_RESPONSE,
} from './schemas/search-audit-events.schema';

describe('Audit contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Audit', {
        SearchAuditEvents: {
          request: SEARCH_AUDIT_EVENTS_REQUEST,
          response: SEARCH_AUDIT_EVENTS_RESPONSE,
        },
      }),
    ).toEqual([]);
  });
});
