import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { LanguageSelectorComponent } from './language-selector.component';

async function renderSelector() {
  const preferencesFacade = {
    language: signal('it').asReadonly(),
    setLanguage: vi.fn(() => Promise.resolve()),
  };
  await render(LanguageSelectorComponent, {
    providers: [
      provideTranslateService(),
      { provide: PreferencesFacade, useValue: preferencesFacade },
    ],
  });
  fireEvent.click(
    screen.getByRole('button', { name: 'shared.shell.language.label' }),
  );
  return preferencesFacade;
}

describe('LanguageSelectorComponent', () => {
  it('offers the four languages and marks the current one', async () => {
    await renderSelector();

    expect(await screen.findAllByRole('menuitemradio')).toHaveLength(4);
    expect(
      screen
        .getByRole('menuitemradio', {
          name: 'shared.shell.language.names.it',
        })
        .getAttribute('aria-checked'),
    ).toBe('true');
  });

  it('switches to the chosen language', async () => {
    const preferencesFacade = await renderSelector();

    fireEvent.click(
      await screen.findByRole('menuitemradio', {
        name: 'shared.shell.language.names.de',
      }),
    );

    expect(preferencesFacade.setLanguage).toHaveBeenCalledWith('de');
  });
});
