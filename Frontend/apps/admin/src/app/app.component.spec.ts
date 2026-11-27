import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { InfoFacade } from '#kb-agent/shared/data-access/info';
import { AuthLayoutComponent } from '#kb-agent/shared/feature/shell';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  it('shows the layout of the current route', async () => {
    await render(AppComponent, {
      providers: [
        provideTranslateService(),
        provideRouter([{ path: '', component: AuthLayoutComponent }]),
        {
          provide: InfoFacade,
          useValue: { version: () => null, load: () => Promise.resolve() },
        },
      ],
      initialRoute: '/',
    });

    expect(
      await screen.findByRole('button', { name: 'shared.shell.theme.label' }),
    ).toBeTruthy();
  });
});
