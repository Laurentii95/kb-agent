import { Injectable, Injector } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import {
  ApiProblemError,
  HttpErrorReporter,
} from '#kb-agent/shared/data-access/http';

const UNEXPECTED_ERROR_KEY = 'shared.shell.unexpectedError';
const CLOSE_KEY = 'shared.shell.close';

/**
 * Reports failed requests in error toasts: the message of the backend problem, or a generic message for any other
 * failure.
 */
@Injectable()
export class ToastErrorReporter extends HttpErrorReporter {
  constructor(
    private readonly _injector: Injector,
    private readonly _translateService: TranslateService,
  ) {
    super();
  }

  public report(error: Error): void {
    void import('#kb-agent/shared/ui/toast').then((toast) =>
      this._injector
        .get(toast.ToastService)
        .showError(this._messageOf(error), this._translate(CLOSE_KEY)),
    );
  }

  private _messageOf(error: Error): string {
    return error instanceof ApiProblemError
      ? error.message
      : this._translate(UNEXPECTED_ERROR_KEY);
  }

  private _translate(key: string): string {
    return String(this._translateService.instant(key));
  }
}
