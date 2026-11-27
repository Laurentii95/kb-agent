import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AppVersionComponent } from '#kb-agent/shared/feature/version';
import { LanguageSelectorComponent } from '../language-selector/language-selector.component';
import { ThemeSelectorComponent } from '../theme-selector/theme-selector.component';

/**
 * The layout of the pages shown before sign-in: a reduced top bar with the theme and language selectors, and the page
 * centered in the viewport.
 */
@Component({
  imports: [
    AppVersionComponent,
    LanguageSelectorComponent,
    RouterOutlet,
    ThemeSelectorComponent,
  ],
  selector: 'kb-auth-layout',
  styleUrl: './auth-layout.component.scss',
  templateUrl: './auth-layout.component.html',
})
export class AuthLayoutComponent {}
