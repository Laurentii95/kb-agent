/**
 * Tells the user about failed backend requests; the applications provide the implementation.
 */
export abstract class HttpErrorReporter {
  /**
   * Reports a failed request.
   *
   * @param error The failure: an `ApiProblemError` when the backend answered with a problem, any other error otherwise.
   */
  public abstract report(error: Error): void;
}
