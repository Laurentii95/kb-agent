import * as z from 'zod';
import { pagedResponse } from './paged-response';

const PAGE = pagedResponse(z.object({ id: z.int() }));

describe('pagedResponse', () => {
  it('accepts a page of results with its total count, offset and limit', () => {
    const page = { items: [{ id: 1 }], totalCount: 3, offset: 0, limit: 1 };

    expect(PAGE.parse(page)).toEqual(page);
  });

  it('rejects a page whose results do not match the item schema', () => {
    expect(() =>
      PAGE.parse({
        items: [{ id: 'one' }],
        totalCount: 1,
        offset: 0,
        limit: 1,
      }),
    ).toThrow(z.ZodError);
  });
});
