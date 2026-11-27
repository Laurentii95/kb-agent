import { Provider } from '@angular/core';
import { MAT_ICON_DEFAULT_OPTIONS } from '@angular/material/icon';

const MATERIAL_SYMBOLS_FONT_SET = 'material-symbols-outlined';

/**
 * Shows every `<mat-icon>` with the Material Symbols font bundled with the theme.
 *
 * @returns The provider to add to the application configuration.
 */
export function provideIcons(): Provider {
  return {
    provide: MAT_ICON_DEFAULT_OPTIONS,
    useValue: { fontSet: MATERIAL_SYMBOLS_FONT_SET },
  };
}
