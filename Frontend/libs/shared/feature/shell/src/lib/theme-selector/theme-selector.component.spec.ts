import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  PreferencesFacade,
  Theme,
} from '#kb-agent/shared/data-access/preferences';
import { ThemeSelectorComponent } from './theme-selector.component';

async function renderSelector(theme: Theme) {
  const preferencesFacade = {
    theme: signal(theme).asReadonly(),
    setTheme: vi.fn(),
  };
  await render(ThemeSelectorComponent, {
    providers: [
      provideTranslateService(),
      { provide: PreferencesFacade, useValue: preferencesFacade },
    ],
  });
  fireEvent.click(
    screen.getByRole('button', { name: 'shared.shell.theme.label' }),
  );
  return preferencesFacade;
}

describe('ThemeSelectorComponent', () => {
  it('offers the three themes and marks the current one', async () => {
    await renderSelector('dark');

    const options = await screen.findAllByRole('menuitemradio');
    expect(options.map((option) => option.textContent?.trim())).toEqual([
      'light_modeshared.shell.theme.light',
      'dark_modeshared.shell.theme.dark',
      'brightness_autoshared.shell.theme.system',
    ]);
    expect(
      screen
        .getByRole('menuitemradio', { name: /shared.shell.theme.dark/ })
        .getAttribute('aria-checked'),
    ).toBe('true');
  });

  it('switches to the chosen theme', async () => {
    const preferencesFacade = await renderSelector('system');

    fireEvent.click(
      await screen.findByRole('menuitemradio', {
        name: /shared.shell.theme.light/,
      }),
    );

    expect(preferencesFacade.setTheme).toHaveBeenCalledWith('light');
  });
});
