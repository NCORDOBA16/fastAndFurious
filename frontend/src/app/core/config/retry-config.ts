import { Service } from '@angular/core';
import { environment } from '../../../environments/environment';

export interface RetrySettings {
  maxAttempts: number;
  baseDelayMs: number;
}

export function readRetrySettings(source: {
  authRetryMaxAttempts?: unknown;
  authRetryBaseDelayMs?: unknown;
}): RetrySettings {
  const maxAttempts = Number(source.authRetryMaxAttempts);
  const baseDelayMs = Number(source.authRetryBaseDelayMs);
  if (!Number.isInteger(maxAttempts) || maxAttempts < 1) {
    throw new Error('AUTH_RETRY_MAX_ATTEMPTS es obligatorio y debe ser un entero mayor o igual a 1.');
  }
  if (!Number.isFinite(baseDelayMs) || baseDelayMs < 0) {
    throw new Error('AUTH_RETRY_BASE_DELAY_MS es obligatorio y debe ser un número mayor o igual a 0.');
  }
  return { maxAttempts, baseDelayMs };
}

@Service()
export class RetryConfig {
  readonly settings: RetrySettings = readRetrySettings(environment);
}
