import { BreakpointObserver } from '@angular/cdk/layout';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { fireEvent, render, screen } from '@testing-library/angular';
import { of } from 'rxjs';
import { HttpActivityFacade } from '#kb-agent/shared/data-access/http';
import { InfoFacade } from '#kb-agent/shared/data-access/info';
import { PreferencesFacade } from '#kb-agent/shared/data-access/preferences';
import { ShellComponent } from './shell.component';

const MENU = [
  { label: 'admin.workspace', icon: 'workspaces', path: '/' },
  { label: 'admin.members', icon: 'group', path: '/members' },
];

const TEMPLATE = `
  <kb-shell [appTitle]="appTitle" [menu]="menu">
    <button kbShellUserMenu>Account</button>
    <p>Page content</p>
  </kb-shell>
`;

async function renderShell(
  options: { handset?: boolean; busy?: boolean; appTitle?: string | null } = {},
) {
  const sidebarCollapsed = signal(false);
  const preferencesFacade = {
    theme: signal('system').asReadonly(),
    language: signal('en').asReadonly(),
    sidebarCollapsed: sidebarCollapsed.asReadonly(),
    setSidebarCollapsed: vi.fn((collapsed: boolean) =>
      sidebarCollapsed.set(collapsed),
    ),
  };
  await render(TEMPLATE, {
    imports: [ShellComponent],
    componentProperties: {
      menu: MENU,
      appTitle:
        options.appTitle === undefined ? 'admin.title' : options.appTitle,
    },
    providers: [
      provideTranslateService(),
      provideRouter([]),
      { provide: PreferencesFacade, useValue: preferencesFacade },
      {
        provide: HttpActivityFacade,
        useValue: { busy: signal(options.busy ?? false).asReadonly() },
      },
      {
        provide: InfoFacade,
        useValue: { version: () => '0.1.0', load: () => Promise.resolve() },
      },
      {
        provide: BreakpointObserver,
        useValue: {
          observe: () => of({ matches: options.handset ?? false }),
        },
      },
    ],
  });
  return preferencesFacade;
}

describe('ShellComponent', () => {
  it('shows the menu, the top bar slots and the page', async () => {
    await renderShell();

    expect(screen.getByRole('link', { name: 'admin.workspace' })).toBeTruthy();
    expect(screen.getByRole('link', { name: 'admin.members' })).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Account' })).toBeTruthy();
    expect(screen.getByText('Page content')).toBeTruthy();
    expect(screen.getByText('admin.title')).toBeTruthy();
  });

  it('shows the product name alone when the application has no title', async () => {
    await renderShell({ appTitle: null });

    expect(screen.getByText('kb-agent')).toBeTruthy();
    expect(screen.queryByText('admin.title')).toBeNull();
  });

  it('collapses the sidebar to its icons on desktop', async () => {
    const preferencesFacade = await renderShell();

    fireEvent.click(
      screen.getByRole('button', { name: 'shared.shell.toggleMenu' }),
    );

    expect(preferencesFacade.setSidebarCollapsed).toHaveBeenCalledWith(true);
  });

  it('opens the sidebar over the page on handsets instead of collapsing it', async () => {
    const preferencesFacade = await renderShell({ handset: true });

    fireEvent.click(
      screen.getByRole('button', { name: 'shared.shell.toggleMenu' }),
    );

    expect(preferencesFacade.setSidebarCollapsed).not.toHaveBeenCalled();
  });

  it('shows a progress bar while requests are pending', async () => {
    await renderShell({ busy: true });

    expect(
      screen.getByRole('progressbar', { name: 'shared.shell.loading' }),
    ).toBeTruthy();
  });

  it('shows no progress bar when nothing is pending', async () => {
    await renderShell();

    expect(screen.queryByRole('progressbar')).toBeNull();
  });

  it('opens the command palette with Ctrl+K', async () => {
    await renderShell();
    const open = vi.spyOn(TestBed.inject(MatDialog), 'open');

    fireEvent.keyDown(document, { key: 'k', ctrlKey: true });

    expect(open).toHaveBeenCalledOnce();
  });
});
