import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideTranslateService, TranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { InfoFacade } from '#kb-agent/shared/data-access/info';
import { AppVersionComponent } from './app-version.component';

async function renderWithVersion(version: string | null) {
  const infoFacade = {
    version: signal(version).asReadonly(),
    load: vi.fn(() => Promise.resolve()),
  };
  await render(AppVersionComponent, {
    providers: [
      provideTranslateService({ lang: 'en' }),
      { provide: InfoFacade, useValue: infoFacade },
    ],
    configureTestBed: () =>
      TestBed.inject(TranslateService).setTranslation('en', {
        shared: { version: { label: 'Version {{version}}' } },
      }),
  });
  return infoFacade;
}

describe('AppVersionComponent', () => {
  it('loads the version of the running build', async () => {
    const infoFacade = await renderWithVersion(null);

    expect(infoFacade.load).toHaveBeenCalledOnce();
  });

  it('shows the loaded version', async () => {
    await renderWithVersion('1.4.0+3f9a2c1');

    expect(screen.getByText('Version 1.4.0+3f9a2c1')).toBeTruthy();
  });

  it('shows nothing until the version is loaded', async () => {
    await renderWithVersion(null);

    expect(screen.queryByText(/Version/)).toBeNull();
  });
});
