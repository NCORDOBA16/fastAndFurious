import { DatabaseAvailability, HealthHttpResult, HealthSnapshot } from '../../domain/models/health.model';
import { collectErrorText } from '../../domain/models/api-response.model';

const HEALTHY_TOKENS = new Set(['healthy', 'ready', 'live', 'ok', 'true']);
const DATABASE_KEY = /(sql|database|db|ef|mssql|postgres)/i;
const DATABASE_TEXT = /(sql server|sqlserver|database|base de datos|mssql)/i;

export function parseHealthBody(body: unknown): unknown {
  if (typeof body !== 'string') {
    return body;
  }
  const trimmed = body.trim();
  if (!trimmed) {
    return '';
  }
  if (trimmed.startsWith('{') || trimmed.startsWith('[')) {
    try {
      return JSON.parse(trimmed) as unknown;
    } catch {
      return trimmed;
    }
  }
  return trimmed;
}

export function isSuccessfulHttp(result: HealthHttpResult): boolean {
  return result.reachable && result.status >= 200 && result.status < 300;
}

export function isHealthyPayload(body: unknown): boolean {
  const parsed = parseHealthBody(body);
  if (parsed === '' || parsed === null || parsed === undefined) {
    return true;
  }
  if (typeof parsed === 'boolean') {
    return parsed;
  }
  if (typeof parsed === 'string') {
    return HEALTHY_TOKENS.has(parsed.trim().toLowerCase());
  }
  if (typeof parsed !== 'object') {
    return false;
  }
  const record = parsed as Record<string, unknown>;
  if (record['succeeded'] === true) {
    return true;
  }
  if (record['succeeded'] === false) {
    return false;
  }
  const status = record['status'];
  if (typeof status === 'string') {
    return HEALTHY_TOKENS.has(status.trim().toLowerCase());
  }
  const data = record['data'];
  if (data && typeof data === 'object') {
    const nested = (data as Record<string, unknown>)['status'];
    if (typeof nested === 'string') {
      return HEALTHY_TOKENS.has(nested.trim().toLowerCase());
    }
  }
  return false;
}

function asRecord(value: unknown): Record<string, unknown> | null {
  const parsed = parseHealthBody(value);
  if (!parsed || typeof parsed !== 'object' || Array.isArray(parsed)) {
    return null;
  }
  return parsed as Record<string, unknown>;
}

function entriesOf(body: unknown): Record<string, unknown> | null {
  const record = asRecord(body);
  if (!record) {
    return null;
  }
  const direct = record['entries'] ?? record['results'];
  if (direct && typeof direct === 'object' && !Array.isArray(direct)) {
    return direct as Record<string, unknown>;
  }
  const data = asRecord(record['data']);
  if (!data) {
    return null;
  }
  const nested = data['entries'] ?? data['results'];
  if (nested && typeof nested === 'object' && !Array.isArray(nested)) {
    return nested as Record<string, unknown>;
  }
  return null;
}

function entryStatus(entry: unknown): string | null {
  if (typeof entry === 'string') {
    return entry;
  }
  if (entry && typeof entry === 'object') {
    const status = (entry as Record<string, unknown>)['status'];
    return typeof status === 'string' ? status : null;
  }
  return null;
}

function payloadText(body: unknown): string {
  const record = asRecord(body);
  if (!record) {
    return typeof body === 'string' ? body : '';
  }
  const message = typeof record['message'] === 'string' ? record['message'] : null;
  return collectErrorText(record['errors'], message);
}

export function databaseStatusFromPayload(body: unknown): DatabaseAvailability | null {
  const entries = entriesOf(body);
  if (entries) {
    let sawDatabase = false;
    let databaseHealthy = true;
    for (const [name, entry] of Object.entries(entries)) {
      if (!DATABASE_KEY.test(name)) {
        continue;
      }
      sawDatabase = true;
      const status = entryStatus(entry);
      if (!status || !HEALTHY_TOKENS.has(status.trim().toLowerCase())) {
        databaseHealthy = false;
      }
    }
    if (sawDatabase) {
      return databaseHealthy ? 'available' : 'unavailable';
    }
  }
  if (DATABASE_TEXT.test(payloadText(body))) {
    return 'unavailable';
  }
  return null;
}

function snapshot(partial: Omit<HealthSnapshot, 'checked' | 'checking'>): HealthSnapshot {
  return { checked: true, checking: false, ...partial };
}

export function backendDownSnapshot(): HealthSnapshot {
  return snapshot({
    healthy: false,
    backendAvailable: false,
    databaseAvailable: false,
    databaseStatus: 'unknown',
    summary: 'El servicio backend no está disponible. No fue posible verificar la base de datos.',
  });
}

export function healthySnapshot(): HealthSnapshot {
  return snapshot({
    healthy: true,
    backendAvailable: true,
    databaseAvailable: true,
    databaseStatus: 'available',
    summary: 'El servicio backend y la base de datos están disponibles.',
  });
}

export function backendUpDatabaseDownSnapshot(): HealthSnapshot {
  return snapshot({
    healthy: false,
    backendAvailable: true,
    databaseAvailable: false,
    databaseStatus: 'unavailable',
    summary: 'El servicio backend está disponible, pero la base de datos no está disponible.',
  });
}

export function backendUpDatabaseUpUnhealthySnapshot(): HealthSnapshot {
  return snapshot({
    healthy: false,
    backendAvailable: true,
    databaseAvailable: true,
    databaseStatus: 'available',
    summary: 'El servicio backend y la base de datos responden, pero la API aún no está lista.',
  });
}

function interpretReadyLike(result: HealthHttpResult, backendAlreadyLive: boolean): HealthSnapshot {
  if (!result.reachable || result.status === 0) {
    return backendDownSnapshot();
  }
  if (isSuccessfulHttp(result) && isHealthyPayload(result.body)) {
    const database = databaseStatusFromPayload(result.body);
    if (database === 'unavailable') {
      return backendUpDatabaseDownSnapshot();
    }
    return healthySnapshot();
  }
  const database = databaseStatusFromPayload(result.body);
  if (database === 'unavailable') {
    return backendUpDatabaseDownSnapshot();
  }
  if (database === 'available') {
    return backendUpDatabaseUpUnhealthySnapshot();
  }
  if (backendAlreadyLive || result.reachable) {
    return backendUpDatabaseDownSnapshot();
  }
  return backendDownSnapshot();
}

export function interpretLegacyReady(result: HealthHttpResult): HealthSnapshot {
  return interpretReadyLike(result, false);
}

export function interpretLiveAndReady(live: HealthHttpResult, ready: HealthHttpResult): HealthSnapshot {
  if (!live.reachable || live.status === 0) {
    return backendDownSnapshot();
  }
  if (!isSuccessfulHttp(live) || !isHealthyPayload(live.body)) {
    return backendDownSnapshot();
  }
  return interpretReadyLike(ready, true);
}
