import { DOCUMENT_STATUS_CHANGED_MESSAGE } from './document-status-changed.schema';

const MESSAGE = {
  documentId: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b',
  collectionId: '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5c',
  status: 'Failed',
  failureReason: 'Unreadable',
  version: 815,
};

describe('DOCUMENT_STATUS_CHANGED_MESSAGE', () => {
  it('accepts a status change sent by the documents hub', () => {
    expect(DOCUMENT_STATUS_CHANGED_MESSAGE.parse(MESSAGE)).toEqual(MESSAGE);
  });

  it('rejects a status the backend does not define', () => {
    expect(
      DOCUMENT_STATUS_CHANGED_MESSAGE.safeParse({ ...MESSAGE, status: 4 })
        .success,
    ).toBe(false);
  });
});
