import { convertToParamMap } from '@angular/router';
import { returnUrlFrom } from './return-url';

describe('returnUrlFrom', () => {
  it('returns a path of the app with its query string', () => {
    expect(
      returnUrlFrom(convertToParamMap({ returnUrl: '/collections?page=2' })),
    ).toBe('/collections?page=2');
  });

  it.each([
    ['another site', 'https://evil.example/collections'],
    ['a protocol-relative address', '//evil.example'],
    ['a backslash address', '/\\evil.example'],
    ['a relative path', 'collections'],
  ])('returns the home page for %s', (_case, returnUrl) => {
    expect(returnUrlFrom(convertToParamMap({ returnUrl }))).toBe('/');
  });

  it('returns the home page without the parameter', () => {
    expect(returnUrlFrom(convertToParamMap({}))).toBe('/');
  });
});
