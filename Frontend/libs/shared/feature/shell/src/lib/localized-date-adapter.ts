import { inject, Provider } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  DateAdapter,
  MAT_DATE_FORMATS,
  MAT_NATIVE_DATE_FORMATS,
  NativeDateAdapter,
} from '@angular/material/core';
import { TranslateService } from '@ngx-translate/core';

/**
 * Provides the dates of the date pickers of a page, shown in the current language and following its changes.
 *
 * @returns The providers to add to the page that shows date pickers.
 */
export function provideLocalizedDateAdapter(): Provider[] {
  return [
    { provide: DateAdapter, useFactory: createLocalizedDateAdapter },
    { provide: MAT_DATE_FORMATS, useValue: MAT_NATIVE_DATE_FORMATS },
  ];
}

function createLocalizedDateAdapter(): DateAdapter<Date> {
  const dateAdapter = new NativeDateAdapter();
  const translateService = inject(TranslateService);
  const language = translateService.getCurrentLang();
  if (language !== null) {
    dateAdapter.setLocale(language);
  }
  translateService.onLangChange
    .pipe(takeUntilDestroyed())
    .subscribe((event) => dateAdapter.setLocale(event.lang));
  return dateAdapter;
}
