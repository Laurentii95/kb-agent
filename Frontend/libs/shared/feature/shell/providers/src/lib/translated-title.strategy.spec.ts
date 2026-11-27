import { TestBed } from '@angular/core/testing';
import { Title } from '@angular/platform-browser';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { provideShell } from './provide-shell';

describe('TranslatedTitleStrategy', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideTranslateService({ lang: 'en' }),
        provideRouter([
          { path: 'members', title: 'admin.members', children: [] },
          { path: 'untitled', children: [] },
        ]),
        provideShell(),
      ],
    });
    const translateService = TestBed.inject(TranslateService);
    translateService.setTranslation('en', { admin: { members: 'Members' } });
    translateService.setTranslation('it', { admin: { members: 'Membri' } });
  });

  it('shows the translated title of the page in the browser tab', async () => {
    await TestBed.inject(Router).navigateByUrl('/members');

    expect(TestBed.inject(Title).getTitle()).toBe('Members · kb-agent');
  });

  it('translates the title again when the language changes', async () => {
    await TestBed.inject(Router).navigateByUrl('/members');

    TestBed.inject(TranslateService).use('it');

    expect(TestBed.inject(Title).getTitle()).toBe('Membri · kb-agent');
  });

  it('shows the product name for a page without a title', async () => {
    await TestBed.inject(Router).navigateByUrl('/untitled');

    expect(TestBed.inject(Title).getTitle()).toBe('kb-agent');
  });
});
