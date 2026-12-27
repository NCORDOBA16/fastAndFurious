import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting, TestRequest } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { vi } from 'vitest';
import { HealthMonitor } from '../../../core/health/health-monitor';
import { HealthStatus } from './health-status';

async function takeRequest(httpMock: HttpTestingController, url: string): Promise<TestRequest> {
  let request: TestRequest | undefined;
  await vi.waitFor(() => {
    const matches = httpMock.match(url);
    expect(matches.length).toBe(1);
    request = matches[0];
  });
  return request!;
}

describe('HealthStatus', () => {
  let fixture: ComponentFixture<HealthStatus>;
  let httpMock: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [HealthStatus],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    fixture = TestBed.createComponent(HealthStatus);
    httpMock = TestBed.inject(HttpTestingController);
    await fixture.whenStable();
  });

  afterEach(() => {
    TestBed.inject(HealthMonitor).stop();
    httpMock.verify();
  });

  it('shows the healthy backend indicator', async () => {
    const monitor = TestBed.inject(HealthMonitor);
    const pending = monitor.check();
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
    await pending;
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Backend activo');
  });

  it('hides the indicator when the backend is not healthy', () => {
    expect((fixture.nativeElement as HTMLElement).textContent).not.toContain('Backend activo');
  });
});
