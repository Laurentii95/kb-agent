import { render, screen } from '@testing-library/angular';
import { AppComponent } from './app.component';

describe('AppComponent', () => {
  it('renders the main landmark', async () => {
    await render(AppComponent);

    expect(screen.getByRole('main')).toBeTruthy();
  });
});
