import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { HealthMonitor } from '../../../core/health/health-monitor';
import { HealthUnavailable } from './health-unavailable';

async function takeRequest(httpMock: HttpTestingController, url: string): Promise<TestRequest> {
  let request: TestRequest | undefined;
  await vi.waitFor(() => {
    const matches = httpMock.match(url);
    expect(matches.length).toBe(1);
    request = matches[0];
  });
  return request!;
}

describe('HealthUnavailable', () => {
  let fixture: ComponentFixture<HealthUnavailable>;
  let httpMock: HttpTestingController;
  let monitor: HealthMonitor;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HealthUnavailable],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    fixture = TestBed.createComponent(HealthUnavailable);
    httpMock = TestBed.inject(HttpTestingController);
    monitor = TestBed.inject(HealthMonitor);
    await fixture.whenStable();
  });

  afterEach(() => {
    monitor.stop();
    httpMock.verify();
  });

  it('shows that the backend is unavailable when liveness fails', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).error(new ProgressEvent('error'));
    await pending;
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Servicio no disponible');
    expect(text).toContain('Servicio backend');
    expect(text).toContain('No disponible');
    expect(text).toContain('Base de datos');
    expect(text).toContain('No verificada');
  });

  it('shows that the backend is up and the database is down', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).flush({
      succeeded: true,
      httpCode: 200,
      data: { status: 'live' },
      message: 'Vivo',
      errors: [],
    });
    (await takeRequest(httpMock, '/health')).flush(
      {
        succeeded: false,
        httpCode: 503,
        message: 'Unhealthy',
        errors: ['database'],
        data: { status: 'Unhealthy', entries: { database: { status: 'Unhealthy' }, self: { status: 'Healthy' } } },
      },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await pending;
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('El servicio backend está disponible, pero la base de datos no está disponible.');
    expect(text).toContain('Disponible');
    expect(text).toContain('No disponible');
  });

  it('shows the database as available when readiness fails for another reason', async () => {
    const pending = monitor.check();
    (await takeRequest(httpMock, '/health/live')).flush({
      succeeded: true,
      httpCode: 200,
      data: { status: 'live' },
      message: 'Vivo',
      errors: [],
    });
    (await takeRequest(httpMock, '/health')).flush(
      {
        succeeded: false,
        httpCode: 503,
        message: 'Unhealthy',
        errors: ['startup'],
        data: {
          status: 'Unhealthy',
          entries: { database: { status: 'Healthy' }, startup: { status: 'Unhealthy' } },
        },
      },
      { status: 503, statusText: 'Service Unavailable' },
    );
    await pending;
    await fixture.whenStable();
    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('aún no está lista');
    expect(text).toContain('Disponible');
  });

  it('retries the health check from the unavailable screen', async () => {
    const first = monitor.check();
    (await takeRequest(httpMock, '/health/live')).error(new ProgressEvent('error'));
    await first;
    await fixture.whenStable();
    const button = (fixture.nativeElement as HTMLElement).querySelector('button');
    button?.click();
    (await takeRequest(httpMock, '/health/live')).flush({
      succeeded: true,
      httpCode: 200,
      data: { status: 'live' },
      message: 'Vivo',
      errors: [],
    });
    (await takeRequest(httpMock, '/health')).flush({
      succeeded: true,
      httpCode: 200,
      message: 'Healthy',
      errors: [],
      data: { status: 'Healthy', entries: { database: { status: 'Healthy' } } },
    });
    await vi.waitFor(() => expect(monitor.healthy()).toBe(true));
  });
});
