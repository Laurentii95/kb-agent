import { render, screen } from '@testing-library/angular';
import { BadgeComponent } from './badge.component';

describe('BadgeComponent', () => {
  it('shows its icon and its label', async () => {
    await render(
      `<kb-badge tone="tertiary" icon="shield_person">Manager</kb-badge>`,
      { imports: [BadgeComponent] },
    );

    expect(screen.getByText('shield_person')).toBeTruthy();
    expect(screen.getByText('Manager')).toBeTruthy();
  });

  it('hides its icon from assistive technologies', async () => {
    await render(`<kb-badge icon="visibility">Viewer</kb-badge>`, {
      imports: [BadgeComponent],
    });

    expect(screen.getByText('visibility').getAttribute('aria-hidden')).toBe(
      'true',
    );
  });

  it('shows the label alone when it has no icon', async () => {
    await render(`<kb-badge>Draft</kb-badge>`, { imports: [BadgeComponent] });

    expect(screen.getByText('Draft').textContent.trim()).toBe('Draft');
  });
});
