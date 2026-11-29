import { Component } from '@angular/core';
import { MatIconButton } from '@angular/material/button';
import { MatIcon } from '@angular/material/icon';
import { MatMenu, MatMenuItem, MatMenuTrigger } from '@angular/material/menu';
import { MatTooltip } from '@angular/material/tooltip';
import { TranslatePipe } from '@ngx-translate/core';
import {
  PreferencesFacade,
  Theme,
  THEMES,
} from '#kb-agent/shared/data-access/preferences';

const THEME_ICONS: Readonly<Record<Theme, string>> = {
  light: 'light_mode',
  dark: 'dark_mode',
  system: 'brightness_auto',
};

/**
 * The button of the top bar to choose the color theme: light, dark or the system one.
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
  selector: 'kb-theme-selector',
  styleUrl: './theme-selector.component.scss',
  templateUrl: './theme-selector.component.html',
})
export class ThemeSelectorComponent {
  protected readonly themes = THEMES;
  protected readonly icons = THEME_ICONS;
  protected readonly theme = this._preferencesFacade.theme;

  constructor(private readonly _preferencesFacade: PreferencesFacade) {}

  protected async select(theme: Theme): Promise<void> {
    await this._preferencesFacade.setTheme(theme);
  }
}
