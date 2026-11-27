import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { PageHeaderComponent } from './page-header.component';

const TEMPLATE = `
  <kb-page-header heading="Members"><button>Invite</button></kb-page-header>
`;

const ROUTES = [
  {
    path: '',
    data: { breadcrumb: 'admin.workspace' },
    children: [
      {
        path: 'members',
        data: { breadcrumb: 'admin.members' },
        children: [],
      },
      { path: 'alone', children: [] },
    ],
  },
];

async function renderAt(url: string): Promise<void> {
  await render(TEMPLATE, {
    imports: [PageHeaderComponent],
    providers: [provideTranslateService(), provideRouter(ROUTES)],
  });
  await TestBed.inject(Router).navigateByUrl(url);
}

describe('PageHeaderComponent', () => {
  it('shows the title and the actions of the page', async () => {
    await renderAt('/members');

    expect(
      await screen.findByRole('heading', { name: 'Members' }),
    ).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Invite' })).toBeTruthy();
  });

  it('shows the breadcrumbs of the routes, linking every step but the current one', async () => {
    await renderAt('/members');

    const workspace = await screen.findByRole('link', {
      name: 'admin.workspace',
    });
    expect(workspace.getAttribute('href')).toBe('/');
    expect(screen.getByText('admin.members').getAttribute('aria-current')).toBe(
      'page',
    );
  });

  it('shows no breadcrumbs when the page is the only step', async () => {
    await renderAt('/alone');

    await screen.findAllByRole('heading', { name: 'Members' });
    expect(screen.queryByRole('navigation')).toBeNull();
  });
});
