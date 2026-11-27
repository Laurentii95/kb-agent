import { Component } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { TranslatePipe } from '@ngx-translate/core';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import {
  SUPPORTED_LANGUAGES,
  SupportedLanguage,
} from '#kb-agent/shared/util/i18n';

const LANGUAGE_FLAGS: Readonly<Record<SupportedLanguage, string>> = {
  en: 'gb',
  it: 'it',
  de: 'de',
  es: 'es',
};

/**
 * The button of the top bar to choose the language of the UI, each language shown with its flag.
 */
@Component({
  imports: [
    MatIcon,
    MatIconButton,
    MatMenu,
    MatMenuItem,
    MatMenuTrigger,
    MatTooltip,
    TranslatePipe,
  ],
  selector: 'kb-language-selector',
  styleUrl: './language-selector.component.scss',
  templateUrl: './language-selector.component.html',
})
export class LanguageSelectorComponent {
  protected readonly languages = SUPPORTED_LANGUAGES;
  protected readonly flags = LANGUAGE_FLAGS;
  protected readonly language = this._preferencesFacade.language;

  constructor(private readonly _preferencesFacade: PreferencesFacade) {}

  protected async select(language: SupportedLanguage): Promise<void> {
    await this._preferencesFacade.setLanguage(language);
  }
}
