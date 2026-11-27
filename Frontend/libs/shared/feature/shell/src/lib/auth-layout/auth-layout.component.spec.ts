import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { InfoFacade } from '#kb-agent/shared/data-access/info';
import { AuthLayoutComponent } from './auth-layout.component';

describe('AuthLayoutComponent', () => {
  it('frames the page with the theme and language selectors', async () => {
    await render(AuthLayoutComponent, {
      providers: [
        provideTranslateService(),
        provideRouter([]),
        {
          provide: InfoFacade,
          useValue: { version: () => '0.1.0', load: () => Promise.resolve() },
        },
      ],
    });

    expect(screen.getByRole('main')).toBeTruthy();
    expect(
      screen.getByRole('button', { name: 'shared.shell.theme.label' }),
    ).toBeTruthy();
    expect(
      screen.getByRole('button', { name: 'shared.shell.language.label' }),
    ).toBeTruthy();
    expect(screen.getByText(/shared.version.label/)).toBeTruthy();
  });
});
