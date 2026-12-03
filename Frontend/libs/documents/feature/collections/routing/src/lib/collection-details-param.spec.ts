import { convertToParamMap } from '@angular/router';
import {
  COLLECTION_DETAILS_PARAM,
  collectionDetailsIdFrom,
} from './collection-details-param';

const COLLECTION_ID = '0193a5b2-7c1d-7e4f-8a9b-0c1d2e3f4a5b';

describe('collectionDetailsIdFrom', () => {
  it('reads the identifier of the collection', () => {
    expect(
      collectionDetailsIdFrom(
        convertToParamMap({ [COLLECTION_DETAILS_PARAM]: COLLECTION_ID }),
      ),
    ).toBe(COLLECTION_ID);
  });

  it('ignores a missing parameter', () => {
    expect(collectionDetailsIdFrom(convertToParamMap({}))).toBeNull();
  });

  it('ignores a value that is not an identifier', () => {
    expect(
      collectionDetailsIdFrom(
        convertToParamMap({ [COLLECTION_DETAILS_PARAM]: '<script>' }),
      ),
    ).toBeNull();
  });
});
