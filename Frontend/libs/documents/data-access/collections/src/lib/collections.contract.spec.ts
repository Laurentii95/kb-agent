import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import {
  CREATE_COLLECTION_REQUEST,
  CREATE_COLLECTION_RESPONSE,
} from './schemas/create-collection.schema';
import { GET_COLLECTION_RESPONSE } from './schemas/get-collection.schema';
import {
  SEARCH_COLLECTIONS_REQUEST,
  SEARCH_COLLECTIONS_RESPONSE,
} from './schemas/search-collections.schema';
import {
  UPDATE_COLLECTION_REQUEST,
  UPDATE_COLLECTION_RESPONSE,
} from './schemas/update-collection.schema';

describe('Collections contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Collections', {
        SearchCollections: {
          request: SEARCH_COLLECTIONS_REQUEST,
          response: SEARCH_COLLECTIONS_RESPONSE,
        },
        GetCollection: { response: GET_COLLECTION_RESPONSE },
        CreateCollection: {
          request: CREATE_COLLECTION_REQUEST,
          response: CREATE_COLLECTION_RESPONSE,
        },
        UpdateCollection: {
          request: UPDATE_COLLECTION_REQUEST,
          response: UPDATE_COLLECTION_RESPONSE,
        },
        DeleteCollection: {},
      }),
    ).toEqual([]);
  });
});
