export interface ApiResponse<T> {
  errors: unknown;
  message: string | null;
  data: T | null;
  succeeded: boolean;
  httpCode: number;
}

export class ApiClientError extends Error {
  readonly errors: unknown;
  readonly httpCode: number;
  readonly payload: ApiResponse<unknown> | null;

  constructor(message: string, httpCode: number, errors: unknown = null, payload: ApiResponse<unknown> | null = null) {
    super(message);
    this.name = 'ApiClientError';
    this.httpCode = httpCode;
    this.errors = errors;
    this.payload = payload;
  }
}

export function isApiResponse(value: unknown): value is ApiResponse<unknown> {
  if (value === null || typeof value !== 'object') {
    return false;
  }
  const candidate = value as Record<string, unknown>;
  return 'succeeded' in candidate && 'httpCode' in candidate && 'data' in candidate;
}

export function collectErrorText(errors: unknown, message: string | null): string {
  const parts: string[] = [];
  if (message) {
    parts.push(message);
  }
  if (typeof errors === 'string') {
    parts.push(errors);
  } else if (Array.isArray(errors)) {
    for (const item of errors) {
      if (typeof item === 'string') {
        parts.push(item);
      } else if (item && typeof item === 'object') {
        parts.push(JSON.stringify(item));
      }
    }
  } else if (errors && typeof errors === 'object') {
    parts.push(JSON.stringify(errors));
  }
  return parts.join(' ');
}

export function isUserBlockedPayload(errors: unknown, message: string | null): boolean {
  return collectErrorText(errors, message).toUpperCase().includes('USER_BLOCKED');
}
