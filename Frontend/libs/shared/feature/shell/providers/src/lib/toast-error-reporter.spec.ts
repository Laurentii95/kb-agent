import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import {
  ApiProblemError,
  HttpErrorReporter,
} from '#kb-agent/shared/data-access/http';
import { ToastService } from '#kb-agent/shared/ui/toast';
import { provideShell } from './provide-shell';

function reporterWithToasts() {
  const toastService = { showError: vi.fn() };
  TestBed.configureTestingModule({
    providers: [
      provideTranslateService(),
      provideShell(),
      { provide: ToastService, useValue: toastService },
    ],
  });
  return { reporter: TestBed.inject(HttpErrorReporter), toastService };
}

describe('ToastErrorReporter', () => {
  it('shows the message of a backend problem', async () => {
    const { reporter, toastService } = reporterWithToasts();

    reporter.report(
      new ApiProblemError({
        status: 400,
        title: 'Error',
        detail: 'Wrong email or password.',
        code: 'accounts.invalid_credentials',
      }),
    );

    await vi.waitFor(() => expect(toastService.showError).toHaveBeenCalled());
    expect(toastService.showError).toHaveBeenCalledWith(
      'Wrong email or password.',
      'shared.shell.close',
    );
  });

  it('shows a generic message for any other failure', async () => {
    const { reporter, toastService } = reporterWithToasts();

    reporter.report(new Error('Network down'));

    await vi.waitFor(() => expect(toastService.showError).toHaveBeenCalled());
    expect(toastService.showError).toHaveBeenCalledWith(
      'shared.shell.unexpectedError',
      'shared.shell.close',
    );
  });
});
