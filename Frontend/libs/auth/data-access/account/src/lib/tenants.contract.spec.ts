import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import {
  CREATE_TENANT_REQUEST,
  CREATE_TENANT_RESPONSE,
} from './schemas/create-tenant.schema';

describe('Tenants contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Tenants', {
        CreateTenant: {
          request: CREATE_TENANT_REQUEST,
          response: CREATE_TENANT_RESPONSE,
        },
      }),
    ).toEqual([]);
  });
});
