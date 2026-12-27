import { environment } from '../../../environments/environment';

let runtimeApiBaseUrl = '';

export function normalizeApiBaseUrl(value: unknown): string {
  if (typeof value !== 'string') {
    return '';
  }
  const trimmed = value.trim().replace(/\/$/, '');
  if (!trimmed) {
    return '';
  }
  if (/^https?:\/\//i.test(trimmed)) {
    return trimmed;
  }
  return '';
}

export function setApiBaseUrl(value: unknown): void {
  runtimeApiBaseUrl = normalizeApiBaseUrl(value);
}

export function currentApiBaseUrl(): string {
  return runtimeApiBaseUrl || environment.apiUrl.replace(/\/$/, '');
}

export function apiUrl(path: string): string {
  const base = currentApiBaseUrl();
  const normalized = path.startsWith('/') ? path : `/${path}`;
  return `${base}${normalized}`;
}

export function isAuthRetryUrl(url: string): boolean {
  return /\/api\/auth\/(login|logout|refresh)(?:\?|$)/.test(url);
}

export function isAuthAnonymousUrl(url: string): boolean {
  return /\/api\/auth\/(login|refresh)(?:\?|$)/.test(url);
}

export function isHealthPollUrl(url: string): boolean {
  return /\/health(?:\/(?:live|ready))?(?:\?|$)/.test(url);
}

export function isRuntimeConfigUrl(url: string): boolean {
  return /\/config\.json(?:\?|$)/.test(url);
}

export function isRefreshUrl(url: string): boolean {
  return /\/api\/auth\/refresh(?:\?|$)/.test(url);
}

export function skipsErrorNotification(url: string): boolean {
  return isHealthPollUrl(url) || isRuntimeConfigUrl(url) || isRefreshUrl(url);
}
