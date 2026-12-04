import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { form } from '@angular/forms/signals';
import { ApiProblemError } from './api-problem.error';
import {
  fieldErrors,
  hasErrorCode,
  SERVER_ERROR_KIND,
} from './api-problem-errors';

function problem(errors?: Record<string, string[]>): ApiProblemError {
  return new ApiProblemError({
    status: 400,
    title: 'Error',
    detail: 'Invalid request',
    code: 'validation',
    errors,
  });
}

function createForm() {
  return TestBed.runInInjectionContext(() =>
    form(signal({ email: '', password: '' })),
  );
}

describe('api problem errors', () => {
  it('tells whether a request failed with a backend error code', () => {
    expect(hasErrorCode(problem(), 'validation')).toBe(true);
    expect(hasErrorCode(problem(), 'other')).toBe(false);
    expect(hasErrorCode(new Error('offline'), 'validation')).toBe(false);
  });

  it('binds the field errors of a problem to the fields with the same names', () => {
    const loginForm = createForm();

    const errors = fieldErrors(
      problem({ password: ['Too short.'], other: ['Ignored.'] }),
      loginForm,
    );

    expect(errors).toEqual([
      {
        kind: SERVER_ERROR_KIND,
        message: 'Too short.',
        fieldTree: loginForm.password,
      },
    ]);
  });

  it('binds nothing for an error that is not a backend problem', () => {
    expect(fieldErrors(new Error('offline'), createForm())).toEqual([]);
  });
});
