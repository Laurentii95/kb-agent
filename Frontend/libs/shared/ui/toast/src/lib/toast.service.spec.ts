import { TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { screen, waitFor } from '@testing-library/angular';
import { fireEvent } from '@testing-library/dom';
import { ToastService } from './toast.service';

async function showError(): Promise<void> {
  TestBed.inject(ToastService).showError('Wrong email or password.', 'Close');
  TestBed.tick();
  await vi.advanceTimersByTimeAsync(500);
}

describe('ToastService', () => {
  beforeEach(() => vi.useFakeTimers());

  afterEach(() => {
    TestBed.inject(MatSnackBar).dismiss();
    vi.useRealTimers();
  });

  it('shows the message at the top right with a close button', async () => {
    const open = vi.spyOn(TestBed.inject(MatSnackBar), 'openFromComponent');

    await showError();

    expect(screen.getByText('Wrong email or password.')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Close' })).toBeTruthy();
    expect(open.mock.calls[0][1]).toMatchObject({
      horizontalPosition: 'end',
      verticalPosition: 'top',
    });
  });

  it('closes by itself after a few seconds', async () => {
    await showError();

    await vi.advanceTimersByTimeAsync(6000);

    await waitFor(() =>
      expect(screen.queryByText('Wrong email or password.')).toBeNull(),
    );
  });

  it('closes when the close button is pressed', async () => {
    await showError();

    fireEvent.click(screen.getByRole('button', { name: 'Close' }));
    await vi.advanceTimersByTimeAsync(1000);

    await waitFor(() =>
      expect(screen.queryByText('Wrong email or password.')).toBeNull(),
    );
  });
});
