import { TestBed } from '@angular/core/testing';
import { DateAdapter } from '@angular/material/core';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { provideLocalizedDateAdapter } from './localized-date-adapter';

describe('provideLocalizedDateAdapter', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService({ lang: 'de' }),
        provideLocalizedDateAdapter(),
      ],
    });
  });

  it('shows the dates in the current language', () => {
    expect(TestBed.inject(DateAdapter).getMonthNames('long')[2]).toBe('März');
  });

  it('follows a language change', () => {
    const dateAdapter = TestBed.inject(DateAdapter);

    TestBed.inject(TranslateService).use('it');

    expect(dateAdapter.getMonthNames('long')[2]).toBe('marzo');
  });
});
