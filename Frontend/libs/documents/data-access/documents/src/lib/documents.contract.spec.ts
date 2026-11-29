import {
  contractMismatches,
  INTERNAL_API_DOCUMENT,
} from '#kb-agent/shared/util/api-contract';
import { GET_DOCUMENT_RESPONSE } from './schemas/get-document.schema';
import {
  SEARCH_DOCUMENTS_REQUEST,
  SEARCH_DOCUMENTS_RESPONSE,
} from './schemas/search-documents.schema';
import {
  UPDATE_DOCUMENT_REQUEST,
  UPDATE_DOCUMENT_RESPONSE,
} from './schemas/update-document.schema';
import { UPLOAD_DOCUMENT_RESPONSE } from './schemas/upload-document.schema';

describe('Documents contract', () => {
  it('matches the internal API document', () => {
    expect(
      contractMismatches(INTERNAL_API_DOCUMENT, 'Documents', {
        SearchDocuments: {
          request: SEARCH_DOCUMENTS_REQUEST,
          response: SEARCH_DOCUMENTS_RESPONSE,
        },
        GetDocument: { response: GET_DOCUMENT_RESPONSE },
        UploadDocument: { response: UPLOAD_DOCUMENT_RESPONSE },
        UpdateDocument: {
          request: UPDATE_DOCUMENT_REQUEST,
          response: UPDATE_DOCUMENT_RESPONSE,
        },
        DeleteDocument: {},
      }),
    ).toEqual([]);
  });
});
