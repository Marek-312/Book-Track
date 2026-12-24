import { HttpErrorResponse } from '@angular/common/http';
import { Result } from './models';

export function unwrapResult<T>(result: Result<T> | null | undefined): T {
  if (!result || !result.isSucces || result.value === null || result.value === undefined) {
    throw new Error(result?.error?.message || 'The request could not be completed.');
  }
  return result.value;
}

export function getErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    const payload: unknown = error.error;
    if (typeof payload === 'string' && payload.trim()) {
      return payload;
    }
    if (payload && typeof payload === 'object') {
      const body = payload as Record<string, unknown>;
      const validationErrors = body['errors'];
      if (validationErrors && typeof validationErrors === 'object') {
        const firstGroup = Object.values(validationErrors as Record<string, unknown>)[0];
        if (Array.isArray(firstGroup) && typeof firstGroup[0] === 'string') {
          return firstGroup[0];
        }
      }
      if (typeof body['message'] === 'string' && body['message'].trim()) {
        return body['message'];
      }
      if (typeof body['title'] === 'string' && body['title'].trim()) {
        return body['title'];
      }
    }
    if (error.status === 0) {
      return 'Cannot reach the server. Please check that the API is running and try again.';
    }
    if (error.status >= 500) {
      return 'The server is having trouble right now. Please try again in a moment.';
    }
    return error.message || `The request failed (${error.status}).`;
  }
  if (error instanceof Error && error.message) {
    return error.message;
  }
  return 'Something went wrong. Please try again.';
}
