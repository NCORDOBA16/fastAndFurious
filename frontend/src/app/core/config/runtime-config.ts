import { HttpClient } from '@angular/common/http';
import { inject, Service, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { normalizeApiBaseUrl, setApiBaseUrl } from '../http/api-url';

export const DEFAULT_HEALTHCHECK_INTERVAL_MINUTES = 5;
export const HEALTHCHECK_INTERVAL_ENV = 'HEALTHCHECK_INTERVAL_MINUTES';

export interface RuntimeConfigFile {
  healthcheckIntervalMinutes?: unknown;
  HEALTHCHECK_INTERVAL_MINUTES?: unknown;
  apiBaseUrl?: unknown;
  API_BASE_URL?: unknown;
}

export function parseHealthcheckIntervalMinutes(value: unknown): number {
  if (value === undefined || value === null || value === '') {
    return DEFAULT_HEALTHCHECK_INTERVAL_MINUTES;
  }
  const parsed = typeof value === 'number' ? value : Number(String(value).trim());
  if (!Number.isFinite(parsed) || parsed <= 0) {
    return DEFAULT_HEALTHCHECK_INTERVAL_MINUTES;
  }
  return parsed;
}

export function readHealthcheckIntervalMinutes(source: RuntimeConfigFile | null | undefined): number {
  if (!source) {
    return DEFAULT_HEALTHCHECK_INTERVAL_MINUTES;
  }
  if (source.healthcheckIntervalMinutes !== undefined) {
    return parseHealthcheckIntervalMinutes(source.healthcheckIntervalMinutes);
  }
  return parseHealthcheckIntervalMinutes(source.HEALTHCHECK_INTERVAL_MINUTES);
}

export function readApiBaseUrl(source: RuntimeConfigFile | null | undefined): string {
  if (!source) {
    return '';
  }
  if (source.apiBaseUrl !== undefined) {
    return normalizeApiBaseUrl(source.apiBaseUrl);
  }
  return normalizeApiBaseUrl(source.API_BASE_URL);
}

@Service()
export class RuntimeConfig {
  private readonly http = inject(HttpClient);
  private readonly intervalMinutesSignal = signal(DEFAULT_HEALTHCHECK_INTERVAL_MINUTES);
  private readonly apiBaseUrlSignal = signal('');

  readonly healthcheckIntervalMinutes = this.intervalMinutesSignal.asReadonly();
  readonly apiBaseUrl = this.apiBaseUrlSignal.asReadonly();

  async load(): Promise<void> {
    try {
      const file = await firstValueFrom(this.http.get<RuntimeConfigFile>('/config.json'));
      this.intervalMinutesSignal.set(readHealthcheckIntervalMinutes(file));
      const apiBaseUrl = readApiBaseUrl(file);
      this.apiBaseUrlSignal.set(apiBaseUrl);
      setApiBaseUrl(apiBaseUrl);
    } catch {
      this.intervalMinutesSignal.set(DEFAULT_HEALTHCHECK_INTERVAL_MINUTES);
      this.apiBaseUrlSignal.set('');
      setApiBaseUrl('');
    }
  }
}
