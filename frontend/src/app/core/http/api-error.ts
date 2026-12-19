import { HttpErrorResponse } from '@angular/common/http';

/** A failed request, reduced to what the UI needs to show. */
export interface ApiError {
  status: number;
  /** A sentence that can be shown to the user as-is. */
  message: string;
  /** Per-field messages from a 400 validation response, keyed by the JSON field name (e.g. "startTime"). */
  fieldErrors: Record<string, string[]>;
}

/**
 * Turns any HTTP failure into an ApiError. The API returns ProblemDetails for every error:
 * "detail" holds the rule message (400/404/409) and "errors" holds per-field messages.
 */
export function toApiError(error: unknown): ApiError {
  if (!(error instanceof HttpErrorResponse)) {
    return { status: -1, message: 'Something went wrong. Please try again.', fieldErrors: {} };
  }

  if (error.status === 0) {
    return {
      status: 0,
      message: 'Cannot reach the server. Check that the API is running and try again.',
      fieldErrors: {},
    };
  }

  const body = typeof error.error === 'object' && error.error !== null ? error.error : {};
  return {
    status: error.status,
    message: body.detail ?? body.title ?? `The request failed (HTTP ${error.status}). Please try again.`,
    fieldErrors: body.errors ?? {},
  };
}
