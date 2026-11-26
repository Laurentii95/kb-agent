import { Injectable } from '@angular/core';
import { BackendHttpService } from '#kb-agent/shared/data-access/http';
import { ConfirmEmailRequest } from './schemas/confirm-email.schema';
import { ResendEmailConfirmationRequest } from './schemas/resend-email-confirmation.schema';
import { SignUpRequest } from './schemas/sign-up.schema';

const ACCOUNT_ROUTE_GROUP = '/account';

/**
 * Calls the endpoints of the backend account route group.
 */
@Injectable({ providedIn: 'root' })
export class AccountApiService extends BackendHttpService {
  constructor() {
    super(ACCOUNT_ROUTE_GROUP);
  }

  /**
   * Creates an account with its own workspace; the backend emails the confirmation link.
   *
   * @param request The new account.
   * @returns Resolves when the backend accepted the sign-up, also when the address already has an account.
   */
  public signUp(request: SignUpRequest): Promise<void> {
    return this.post('/sign-up', request);
  }

  /**
   * Confirms the email address of an account with the values of the confirmation link.
   *
   * @param request The values of the confirmation link.
   * @returns Resolves when the address is confirmed.
   */
  public confirmEmail(request: ConfirmEmailRequest): Promise<void> {
    return this.post('/confirm-email', request);
  }

  /**
   * Asks the backend to email the confirmation link again.
   *
   * @param request The account to confirm.
   * @returns Resolves when the backend accepted the request, whether or not the address has an account.
   */
  public resendEmailConfirmation(
    request: ResendEmailConfirmationRequest,
  ): Promise<void> {
    return this.post('/resend-email-confirmation', request);
  }
}
