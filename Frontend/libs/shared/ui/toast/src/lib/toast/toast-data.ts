/**
 * What a toast shows.
 */
export interface ToastData {
  /**
   * The message, already translated.
   */
  readonly message: string;

  /**
   * The accessible label of the close button, already translated.
   */
  readonly closeLabel: string;

  /**
   * How long the toast stays open, in milliseconds.
   */
  readonly durationMs: number;
}
