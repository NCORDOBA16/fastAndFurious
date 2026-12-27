import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { RuntimeConfig } from '../config/runtime-config';
import { HealthMonitor } from './health-monitor';

const liveOk = {
  errors: [],
  message: 'Vivo',
  data: { status: 'live' },
  succeeded: true,
  httpCode: 200,
};

const reportOk = {
  errors: [],
  message: 'Healthy',
  data: {
    status: 'Healthy',
    entries: {
      self: { status: 'Healthy' },
      database: { status: 'Healthy' },
      startup: { status: 'Healthy' },
    },
  },
  succeeded: true,
  httpCode: 200,
};

const reportDbDown = {
  errors: ['database'],
  message: 'Unhealthy',
  data: {
    status: 'Unhealthy',
    entries: {
      self: { status: 'Healthy' },
      database: { status: 'Unhealthy' },
      startup: { status: 'Healthy' },
    },
  },
  succeeded: false,
  httpCode: 503,
};

async function takeRequest(httpMock: HttpTestingController, url: string): Promise<TestRequest> {
  let request: TestRequest | undefined;
  await vi.waitFor(() => {
    const matches = httpMock.match(url);
    expect(matches.length).toBe(1);
    request = matches[0];
  });
  return request!;
}

async function flushLiveThenReport(
  httpMock: HttpTestingController,
  reportBody: object,
  reportStatus = 200,
): Promise<void> {
  (await takeRequest(httpMock, '/health/live')).flush(liveOk);
  const report = await takeRequest(httpMock, '/health');
  if (reportStatus === 200) {
    report.flush(reportBody);
  } else {
    report.flush(reportBody, { status: reportStatus, statusText: 'Service Unavailable' });
  }
}

describe('HealthMonitor', () => {
  let monitor: HealthMonitor;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    monitor = TestBed.inject(HealthMonitor);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    monitor.stop();
    httpMock.verify();
    vi.useRealTimers();
  });

  it('uses the default 5 minute interval when scheduling checks', async () => {
    const intervalSpy = vi.spyOn(globalThis, 'setInterval');
    const pending = monitor.start();
    await flushLiveThenReport(httpMock, reportOk);
    await pending;
    expect(TestBed.inject(RuntimeConfig).healthcheckIntervalMinutes()).toBe(5);
    expect(intervalSpy).toHaveBeenCalledWith(expect.any(Function), 5 * 60_000);
    intervalSpy.mockRestore();
  });

  it('schedules the next check with the runtime interval override', async () => {
    const runtime = TestBed.inject(RuntimeConfig);
    const load = runtime.load();
    httpMock.expectOne('/config.json').flush({ healthcheckIntervalMinutes: 2 });
    await load;

    const intervalSpy = vi.spyOn(globalThis, 'setInterval');
    const pending = monitor.start();
    await flushLiveThenReport(httpMock, reportOk);
    await pending;
    expect(intervalSpy).toHaveBeenCalledWith(expect.any(Function), 2 * 60_000);
    intervalSpy.mockRestore();
  });

  it('marks the backend and database healthy from live and aggregate reports', async () => {
    const pending = monitor.check();
    await flushLiveThenReport(httpMock, reportOk);
    await pending;
    expect(monitor.healthy()).toBe(true);
    expect(monitor.backendAvailable()).toBe(true);
    expect(monitor.databaseAvailable()).toBe(true);
  });

  it('reports backend down when liveness cannot be reached', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).error(new ProgressEvent('error'));
    await pending;
    expect(monitor.healthy()).toBe(false);
    expect(monitor.backendAvailable()).toBe(false);
    expect(monitor.databaseStatus()).toBe('unknown');
    expect(monitor.summary()).toContain('backend no está disponible');
  });

  it('reports the database unavailable when the backend is live', async () => {
    const pending = monitor.check();
    await flushLiveThenReport(httpMock, reportDbDown, 503);
    await pending;
    expect(monitor.healthy()).toBe(false);
    expect(monitor.backendAvailable()).toBe(true);
    expect(monitor.databaseAvailable()).toBe(false);
    expect(monitor.summary()).toContain('base de datos no está disponible');
  });

  it('tolerates the existing ready endpoint when live is missing', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).flush('missing', { status: 404, statusText: 'Not Found' });
    (await takeRequest(httpMock, '/health/ready')).flush({
      errors: [],
      message: 'Lista',
      data: { status: 'ready' },
      succeeded: true,
      httpCode: 200,
    });
    await pending;
    expect(monitor.healthy()).toBe(true);
  });

  it('falls back to the aggregate report when live and ready are missing', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).flush('missing', { status: 404, statusText: 'Not Found' });
    (await takeRequest(httpMock, '/health/ready')).flush('missing', { status: 404, statusText: 'Not Found' });
    (await takeRequest(httpMock, '/health')).flush(reportOk);
    await pending;
    expect(monitor.healthy()).toBe(true);
  });

  it('falls back to ready when live exists and the aggregate report is missing', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).flush(liveOk);
    (await takeRequest(httpMock, '/health')).flush('missing', { status: 404, statusText: 'Not Found' });
    (await takeRequest(httpMock, '/health/ready')).flush({
      errors: [],
      message: 'Lista',
      data: { status: 'ready' },
      succeeded: true,
      httpCode: 200,
    });
    await pending;
    expect(monitor.healthy()).toBe(true);
  });

  it('reuses an in-flight check and runs the scheduled callback', async () => {
    const intervalSpy = vi.spyOn(globalThis, 'setInterval');
    const first = monitor.check();
    const second = monitor.check();
    expect(second).toBe(first);
    await flushLiveThenReport(httpMock, reportOk);
    await first;

    const start = monitor.start();
    await flushLiveThenReport(httpMock, reportOk);
    await start;
    const callback = intervalSpy.mock.calls.at(-1)?.[0] as () => void;
    callback();
    await flushLiveThenReport(httpMock, reportOk);
    expect(monitor.healthy()).toBe(true);
    intervalSpy.mockRestore();
  });
});
