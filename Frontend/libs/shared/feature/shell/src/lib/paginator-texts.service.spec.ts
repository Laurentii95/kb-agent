import { TestBed } from '@angular/core/testing';
import { MatPaginatorIntl } from '@angular/material/paginator';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { PaginatorTextsService } from './paginator-texts.service';

const EN = {
  shared: {
    paginator: {
      itemsPerPage: 'Items per page',
      range: '{{start}} – {{end}} of {{length}}',
      emptyRange: '0 of {{length}}',
    },
  },
};

const IT = {
  shared: {
    paginator: {
      itemsPerPage: 'Elementi per pagina',
      range: '{{start}} – {{end}} di {{length}}',
      emptyRange: '0 di {{length}}',
    },
  },
};

describe('PaginatorTextsService', () => {
  let intl: MatPaginatorIntl;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideTranslateService({ lang: 'en' })],
    });
    const translateService = TestBed.inject(TranslateService);
    translateService.setTranslation('en', EN);
    translateService.setTranslation('it', IT);
    TestBed.inject(PaginatorTextsService).translate();
    intl = TestBed.inject(MatPaginatorIntl);
  });

  it('shows the paginator texts in the current language', () => {
    expect(intl.itemsPerPageLabel).toBe('Items per page');
    expect(intl.getRangeLabel(1, 20, 45)).toBe('21 – 40 of 45');
  });

  it('ends the last page at the total count', () => {
    expect(intl.getRangeLabel(2, 20, 45)).toBe('41 – 45 of 45');
  });

  it('shows an empty range when nothing is found', () => {
    expect(intl.getRangeLabel(0, 20, 0)).toBe('0 of 0');
  });

  it('translates the texts again when the language changes', () => {
    const changed = vi.fn();
    intl.changes.subscribe(changed);

    TestBed.inject(TranslateService).use('it');

    expect(intl.itemsPerPageLabel).toBe('Elementi per pagina');
    expect(intl.getRangeLabel(0, 20, 5)).toBe('1 – 5 di 5');
    expect(changed).toHaveBeenCalled();
  });
});
