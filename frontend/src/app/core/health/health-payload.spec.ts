import {
  backendDownSnapshot,
  databaseStatusFromPayload,
  interpretLegacyReady,
  interpretLiveAndReady,
  isHealthyPayload,
  isSuccessfulHttp,
  parseHealthBody,
} from './health-payload';

describe('health payload', () => {
  it('parses json text and keeps plain health tokens', () => {
    expect(parseHealthBody({ status: 'Healthy' })).toEqual({ status: 'Healthy' });
    expect(parseHealthBody('   ')).toBe('');
    expect(parseHealthBody('{"status":"Healthy"}')).toEqual({ status: 'Healthy' });
    expect(parseHealthBody('[1]')).toEqual([1]);
    expect(parseHealthBody('Healthy')).toBe('Healthy');
    expect(parseHealthBody('{bad')).toBe('{bad');
    expect(isSuccessfulHttp({ reachable: true, status: 200, body: null })).toBe(true);
    expect(isSuccessfulHttp({ reachable: false, status: 200, body: null })).toBe(false);
    expect(isHealthyPayload('')).toBe(true);
    expect(isHealthyPayload(null)).toBe(true);
    expect(isHealthyPayload(true)).toBe(true);
    expect(isHealthyPayload(false)).toBe(false);
    expect(isHealthyPayload('Healthy')).toBe(true);
    expect(isHealthyPayload('Unhealthy')).toBe(false);
    expect(isHealthyPayload(12)).toBe(false);
    expect(isHealthyPayload({ status: 'live' })).toBe(true);
    expect(isHealthyPayload({ status: 'Unhealthy' })).toBe(false);
    expect(isHealthyPayload({ succeeded: true, data: { status: 'ready' } })).toBe(true);
    expect(isHealthyPayload({ succeeded: false })).toBe(false);
    expect(isHealthyPayload({ data: { status: 'ready' } })).toBe(true);
    expect(isHealthyPayload({ data: { status: 'down' } })).toBe(false);
    expect(isHealthyPayload({ foo: 1 })).toBe(false);
  });

  it('reads the database entry from the aggregate health report', () => {
    expect(
      databaseStatusFromPayload({
        succeeded: false,
        data: { entries: { database: { status: 'Unhealthy' }, self: { status: 'Healthy' } } },
      }),
    ).toBe('unavailable');
    expect(
      databaseStatusFromPayload({
        data: { entries: { database: { status: 'Healthy' } } },
      }),
    ).toBe('available');
    expect(databaseStatusFromPayload({ entries: { sqlserver: 'Unhealthy' } })).toBe('unavailable');
    expect(databaseStatusFromPayload({ results: { database: { status: 1 } } })).toBe('unavailable');
    expect(databaseStatusFromPayload({ data: { results: { postgres: { status: 'Healthy' } } } })).toBe('available');
    expect(databaseStatusFromPayload({ entries: { self: { status: 'Healthy' } }, message: 'Lista' })).toBeNull();
    expect(databaseStatusFromPayload({ message: 'SQL Server no responde.' })).toBe('unavailable');
    expect(databaseStatusFromPayload('SQL Server no responde.')).toBe('unavailable');
    expect(databaseStatusFromPayload(12)).toBeNull();
    expect(databaseStatusFromPayload({ message: 'Lista' })).toBeNull();
    expect(databaseStatusFromPayload({ entries: ['database'] })).toBeNull();
  });

  it('treats a legacy ready success as healthy and a network failure as backend down', () => {
    expect(interpretLegacyReady({ reachable: true, status: 200, body: { data: { status: 'ready' }, succeeded: true } }).healthy).toBe(
      true,
    );
    expect(interpretLegacyReady({ reachable: false, status: 0, body: null })).toEqual(backendDownSnapshot());
    expect(
      interpretLegacyReady({
        reachable: true,
        status: 200,
        body: { succeeded: true, data: { entries: { database: { status: 'Unhealthy' } } } },
      }).databaseStatus,
    ).toBe('unavailable');
    expect(
      interpretLegacyReady({
        reachable: true,
        status: 503,
        body: { data: { entries: { database: { status: 'Healthy' }, startup: { status: 'Unhealthy' } } } },
      }).summary,
    ).toContain('aún no está lista');
    expect(interpretLegacyReady({ reachable: true, status: 503, body: { message: 'no lista' } }).backendAvailable).toBe(true);
  });

  it('distinguishes backend down from backend up with the database unavailable', () => {
    const live = {
      reachable: true,
      status: 200,
      body: { succeeded: true, data: { status: 'live' } },
    };
    const dbDown = interpretLiveAndReady(live, {
      reachable: true,
      status: 503,
      body: {
        succeeded: false,
        message: 'Unhealthy',
        data: { entries: { database: { status: 'Unhealthy' }, self: { status: 'Healthy' } } },
      },
    });
    expect(dbDown.backendAvailable).toBe(true);
    expect(dbDown.databaseStatus).toBe('unavailable');
    expect(dbDown.healthy).toBe(false);

    const backendDown = interpretLiveAndReady(
      { reachable: false, status: 0, body: null },
      { reachable: false, status: 0, body: null },
    );
    expect(backendDown.backendAvailable).toBe(false);
    expect(backendDown.databaseStatus).toBe('unknown');

    expect(
      interpretLiveAndReady({ reachable: true, status: 503, body: { succeeded: false } }, live).backendAvailable,
    ).toBe(false);
    expect(
      interpretLiveAndReady(live, { reachable: false, status: 0, body: null }).backendAvailable,
    ).toBe(false);
  });
});
