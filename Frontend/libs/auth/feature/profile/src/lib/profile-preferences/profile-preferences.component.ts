import { Component } from '@angular/core';
import { MatCard, MatCardContent } from '@angular/material/card';
import {
  MatFormField,
  MatLabel,
  MatPrefix,
} from '@angular/material/form-field';
import { MatIcon } from '@angular/material/icon';
import { MatOption, MatSelect } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import {
  PreferencesFacade,
  Theme,
  THEMES,
} from '#kb-agent/shared/data-access/preferences';
import {
  SUPPORTED_LANGUAGES,
  SupportedLanguage,
} from '#kb-agent/shared/util/i18n';

/**
 * The card of the profile with the language and the color theme of the user, saved as soon as they change.
 */
@Component({
  selector: 'kb-profile-preferences',
  imports: [
    MatCard,
    MatCardContent,
    MatFormField,
    MatIcon,
    MatLabel,
    MatOption,
    MatPrefix,
    MatSelect,
    TranslatePipe,
  ],
  templateUrl: './profile-preferences.component.html',
  styleUrl: './profile-preferences.component.scss',
})
export class ProfilePreferencesComponent {
  protected readonly languages = SUPPORTED_LANGUAGES;
  protected readonly themes = THEMES;
  protected readonly language = this._preferencesFacade.language;
  protected readonly theme = this._preferencesFacade.theme;

  constructor(private readonly _preferencesFacade: PreferencesFacade) {}

  protected async selectLanguage(language: SupportedLanguage): Promise<void> {
    await this._preferencesFacade.setLanguage(language);
  }

  protected async selectTheme(theme: Theme): Promise<void> {
    await this._preferencesFacade.setTheme(theme);
  }
}
