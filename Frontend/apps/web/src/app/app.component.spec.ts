import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { InfoFacade } from '#kb-agent/shared/data-access/info';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  beforeEach(async () => {
    await render(AppComponent, {
      providers: [
        provideTranslateService({ lang: 'en' }),
        {
          provide: InfoFacade,
          useValue: {
            version: signal('1.4.0+3f9a2c1').asReadonly(),
            load: () => Promise.resolve(),
          },
        },
      ],
      configureTestBed: () =>
        TestBed.inject(TranslateService).setTranslation('en', {
          shared: { version: { label: 'Version {{version}}' } },
        }),
    });
  });

  it('renders the main landmark', () => {
    expect(screen.getByRole('main')).toBeTruthy();
  });

  it('shows the version of the running build in the footer', () => {
    expect(screen.getByRole('contentinfo').textContent).toContain(
      'Version 1.4.0+3f9a2c1',
    );
  });
});
