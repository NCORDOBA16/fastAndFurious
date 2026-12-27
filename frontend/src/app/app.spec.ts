import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { App } from './app';
import { HealthMonitor } from './core/health/health-monitor';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  afterEach(() => {
    TestBed.inject(HealthMonitor).stop();
    TestBed.inject(HttpTestingController).verify();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('shows the checking screen before the first health result', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Verificando el servicio backend');
  });

  it('shows the unavailable screen when the backend is down', async () => {
    const fixture = TestBed.createComponent(App);
    const monitor = TestBed.inject(HealthMonitor);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = monitor.check();
    let liveRequest = httpMock.match('/health/live')[0];
    await vi.waitFor(() => {
      if (!liveRequest) {
        liveRequest = httpMock.match('/health/live')[0];
      }
      expect(liveRequest).toBeTruthy();
    });
    liveRequest.error(new ProgressEvent('error'));
    await pending;
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Servicio no disponible');
  });

  it('renders the application when the backend is healthy', async () => {
    const fixture = TestBed.createComponent(App);
    const monitor = TestBed.inject(HealthMonitor);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = monitor.check();
    let liveRequest = httpMock.match('/health/live')[0];
    await vi.waitFor(() => {
      if (!liveRequest) {
        liveRequest = httpMock.match('/health/live')[0];
      }
      expect(liveRequest).toBeTruthy();
    });
    liveRequest.flush({
      succeeded: true,
      httpCode: 200,
      data: { status: 'live' },
      message: 'Vivo',
      errors: [],
    });
    let reportRequest = httpMock.match('/health')[0];
    await vi.waitFor(() => {
      if (!reportRequest) {
        reportRequest = httpMock.match('/health')[0];
      }
      expect(reportRequest).toBeTruthy();
    });
    reportRequest.flush({
      succeeded: true,
      httpCode: 200,
      message: 'Healthy',
      errors: [],
      data: { status: 'Healthy', entries: { database: { status: 'Healthy' } } },
    });
    await pending;
    await fixture.whenStable();
    expect((fixture.nativeElement as HTMLElement).querySelector('router-outlet')).toBeTruthy();
  });
});
