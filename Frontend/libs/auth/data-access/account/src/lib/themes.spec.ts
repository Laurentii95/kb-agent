import { THEMES } from '#kb-agent/shared/data-access/preferences';
import { toApiTheme, toUiTheme } from './themes';

describe('themes', () => {
  it('converts every theme of the UI into an account theme and back', () => {
    expect(THEMES.map((theme) => toUiTheme(toApiTheme(theme)))).toEqual(THEMES);
  });

  it('converts the theme that follows the system', () => {
    expect(toApiTheme('system')).toBe('System');
  });
});
