import { HttpErrorResponse } from '@angular/common/http';

/**
 * Extracts a human-readable error message from ASP.NET Core / EkubCircle API responses,
 * normalizing `{ message }`, `{ detail }`, ProblemDetails `{ title }`, and network failures.
 */
export function extractApiError(err: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (!err) return fallback;
  if (typeof err === 'string') return err;

  const httpErr = err as HttpErrorResponse;
  if (httpErr.status === 0) {
    return 'Unable to reach the EkubCircle server. Please check your connection and try again.';
  }

  const body = httpErr.error;
  if (body && typeof body === 'object') {
    if (typeof body.message === 'string' && body.message.trim()) return body.message;
    if (typeof body.detail === 'string' && body.detail.trim()) return body.detail;
    if (typeof body.title === 'string' && body.title.trim()) return body.title;
  } else if (typeof body === 'string' && body.trim() && body.length < 240) {
    return body;
  }

  if (typeof httpErr.message === 'string' && httpErr.status && httpErr.status >= 400) {
    if (httpErr.status === 401) return 'Your session has expired. Please sign in again.';
    if (httpErr.status === 403) return 'You are not authorized to perform this action.';
    if (httpErr.status === 404) return 'The requested record was not found.';
    if (httpErr.status === 409) return 'This change conflicted with a recent update. Please refresh and try again.';
    if (httpErr.status === 429) return 'Too many requests. Please wait a moment and try again.';
  }

  return fallback;
}
