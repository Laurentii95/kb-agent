import { provideTranslateService } from '@ngx-translate/core';
import { render, screen } from '@testing-library/angular';
import { RoleBadgeComponent } from './role-badge.component';

describe('RoleBadgeComponent', () => {
  it('shows the icon and the name of the role', async () => {
    await render(RoleBadgeComponent, {
      inputs: { role: 'Admin' },
      providers: [provideTranslateService()],
    });

    expect(screen.getByText('admin_panel_settings')).toBeTruthy();
    expect(screen.getByText('admin.roles.Admin')).toBeTruthy();
  });

  it('shows the owner with its own icon', async () => {
    await render(RoleBadgeComponent, {
      inputs: { role: 'Owner' },
      providers: [provideTranslateService()],
    });

    expect(screen.getByText('shield_person')).toBeTruthy();
    expect(screen.getByText('admin.roles.Owner')).toBeTruthy();
  });
});
