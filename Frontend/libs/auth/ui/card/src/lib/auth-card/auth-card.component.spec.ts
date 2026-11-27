import { render, screen } from '@testing-library/angular';
import { AuthCardComponent } from './auth-card.component';

const TEMPLATE = `
  <kb-auth-card heading="Sign in" icon="login" [failures]="failures">
    <p>Page content</p>
    <a kbAuthCardLinks href="/sign-up">Sign up</a>
  </kb-auth-card>
`;

function renderCard(failures: number) {
  return render(TEMPLATE, {
    imports: [AuthCardComponent],
    componentProperties: { failures },
  });
}

function card(): Element | null {
  return screen.getByRole('heading', { name: 'Sign in' }).closest('mat-card');
}

describe('AuthCardComponent', () => {
  it('shows the title, the content and the links of the page', async () => {
    await renderCard(0);

    expect(screen.getByRole('heading', { name: 'Sign in' })).toBeTruthy();
    expect(screen.getByText('Page content')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Sign up' })).toBeTruthy();
  });

  it('stays still while no request has failed', async () => {
    await renderCard(0);

    expect(card()?.classList).not.toContain('shake');
  });

  it('shakes when a request of the page fails', async () => {
    const { rerender } = await renderCard(0);

    await rerender({ componentProperties: { failures: 1 } });

    expect(card()?.classList).toContain('shake');
  });
});
