import { InjectionToken } from '@angular/core';
import { SupportedLanguage } from './languages';

/**
 * Reads the language the user chose earlier, to load it first; `null` when they never chose one.
 */
export const PREFERRED_LANGUAGE = new InjectionToken<
  () => SupportedLanguage | null
>('PREFERRED_LANGUAGE');
