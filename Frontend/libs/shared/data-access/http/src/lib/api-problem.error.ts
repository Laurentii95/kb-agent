import { HttpErrorResponse } from '@angular/common/http';
import * as z from 'zod';

const API_PROBLEM = z.object({
  status: z.number().int(),
  title: z.string(),
  detail: z.string(),
  code: z.string(),
  traceId: z.string().optional(),
  errors: z.record(z.string(), z.array(z.string())).optional(),
});

type ApiProblem = z.infer<typeof API_PROBLEM>;

/**
 * An error answered by the backend as a problem, with its stable code and its texts in the current language.
 */
export class ApiProblemError extends Error {
  /**
   * The HTTP status of the response.
   */
  public readonly status: number;

  /**
   * The stable code of the error, which clients may rely on.
   */
  public readonly code: string;

  /**
   * The localized messages of the invalid fields, by field path; empty unless the request was invalid.
   */
  public readonly fieldErrors: Readonly<Record<string, readonly string[]>>;

  /**
   * The trace of the request, to report to support.
   */
  public readonly traceId: string | undefined;

  constructor(problem: ApiProblem) {
    super(problem.detail);
    this.name = 'ApiProblemError';
    this.status = problem.status;
    this.code = problem.code;
    this.fieldErrors = problem.errors ?? {};
    this.traceId = problem.traceId;
  }
}

/**
 * Converts an HTTP error carrying a backend problem into an {@link ApiProblemError}.
 *
 * @param error The error of an HTTP request.
 * @returns The problem error, or the original error when its body is not a backend problem.
 */
export function toApiProblemError(
  error: Error | HttpErrorResponse,
): Error | HttpErrorResponse {
  if (!(error instanceof HttpErrorResponse)) {
    return error;
  }
  const problem = API_PROBLEM.safeParse(error.error);
  return problem.success ? new ApiProblemError(problem.data) : error;
}
