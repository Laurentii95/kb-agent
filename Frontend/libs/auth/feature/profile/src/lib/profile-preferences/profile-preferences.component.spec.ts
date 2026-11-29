import { signal } from '@angular/core';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import {
  PreferencesFacade,
  Theme,
} from '#kb-agent/shared/data-access/preferences';
import { SupportedLanguage } from '#kb-agent/shared/util/i18n';
import { ProfilePreferencesComponent } from './profile-preferences.component';

async function renderPreferences() {
  const preferencesFacade = {
    language: signal<SupportedLanguage>('it').asReadonly(),
    theme: signal<Theme>('system').asReadonly(),
    setLanguage: vi.fn(() => Promise.resolve()),
    setTheme: vi.fn(() => Promise.resolve()),
  };
  await render(ProfilePreferencesComponent, {
    providers: [
      provideTranslateService(),
      { provide: PreferencesFacade, useValue: preferencesFacade },
    ],
  });
  return { preferencesFacade };
}

async function choose(label: string, option: string): Promise<void> {
  fireEvent.click(screen.getByRole('combobox', { name: label }));
  fireEvent.click(await screen.findByRole('option', { name: option }));
}

describe('ProfilePreferencesComponent', () => {
  it('switches the language as soon as it is chosen', async () => {
    const { preferencesFacade } = await renderPreferences();

    await choose(
      'shared.shell.language.label',
      'shared.shell.language.names.de',
    );

    expect(preferencesFacade.setLanguage).toHaveBeenCalledWith('de');
  });

  it('switches the theme as soon as it is chosen', async () => {
    const { preferencesFacade } = await renderPreferences();

    await choose('shared.shell.theme.label', 'shared.shell.theme.dark');

    expect(preferencesFacade.setTheme).toHaveBeenCalledWith('dark');
  });
});
