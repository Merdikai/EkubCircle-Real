import { describe, it, expect } from 'vitest';
import { HttpErrorResponse } from '@angular/common/http';
import { extractApiError } from './api-error.util';

describe('extractApiError', () => {
  it('returns fallback when error is null or undefined', () => {
    expect(extractApiError(null, 'Fallback')).toBe('Fallback');
    expect(extractApiError(undefined, 'Fallback')).toBe('Fallback');
  });

  it('returns message from ASP.NET Core { message } JSON body', () => {
    const err = new HttpErrorResponse({ error: { message: 'Circle is full' }, status: 400 });
    expect(extractApiError(err)).toBe('Circle is full');
  });

  it('returns detail from ProblemDetails { detail } body', () => {
    const err = new HttpErrorResponse({ error: { detail: 'Unauthorized access' }, status: 403 });
    expect(extractApiError(err)).toBe('Unauthorized access');
  });

  it('returns friendly offline message when status is 0', () => {
    const err = new HttpErrorResponse({ status: 0 });
    expect(extractApiError(err)).toContain('Unable to reach');
  });
});
