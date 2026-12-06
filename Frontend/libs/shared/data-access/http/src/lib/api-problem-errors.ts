import { FieldTree, ValidationError } from '@angular/forms/signals';
import { ApiProblemError } from './api-problem.error';

/**
 * The kind of the field errors found by the backend, whose messages are already translated.
 */
export const SERVER_ERROR_KIND = 'server';

type FormValue = string | boolean;

/**
 * Tells whether a request failed with the given backend error code.
 *
 * @param error The rejection of the request.
 * @param code The stable code of the backend error.
 * @returns Whether the error is a backend problem with that code.
 */
export function hasErrorCode(error: Error, code: string): boolean {
  return error instanceof ApiProblemError && error.code === code;
}

/**
 * Binds the field errors of a backend validation problem to the fields of the form with the same names.
 *
 * @param error The rejection of the request.
 * @param form The submitted form, whose fields are named like those of the request.
 * @returns The errors to show under the fields; none when the error is not a validation problem.
 */
export function fieldErrors<
  TModel extends Record<
    string,
    FormValue | readonly Record<string, FormValue>[]
  >,
>(
  error: Error,
  form: FieldTree<TModel>,
): ValidationError.WithOptionalFieldTree[] {
  if (!(error instanceof ApiProblemError)) {
    return [];
  }
  return [...form].flatMap(([name, field]) =>
    (error.fieldErrors[name] ?? []).map((message) => ({
      kind: SERVER_ERROR_KIND,
      message,
      fieldTree: field,
    })),
  );
}
