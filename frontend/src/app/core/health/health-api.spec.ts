import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { unwrapInterceptor } from '../http/unwrap-interceptor';
import { HealthApi } from './health-api';

describe('HealthApi', () => {
  let service: HealthApi;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    service = TestBed.inject(HealthApi);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('parses a successful health payload', async () => {
    const pending = service.probe('/health/live');
    httpMock.expectOne('/health/live').flush({
      succeeded: true,
      httpCode: 200,
      data: { status: 'live' },
      message: 'Vivo',
      errors: [],
    });
    await expect(pending).resolves.toEqual({
      reachable: true,
      status: 200,
      body: { status: 'live' },
    });
  });

  it('marks the backend unreachable when the request fails with status 0', async () => {
    const pending = service.probe('/health/live');
    httpMock.expectOne('/health/live').error(new ProgressEvent('error'));
    await expect(pending).resolves.toEqual({ reachable: false, status: 0, body: null });
  });

  it('keeps a 503 payload so the monitor can inspect the database entry', async () => {
    const pending = service.probe('/health');
    httpMock.expectOne('/health').flush(
      {
        succeeded: false,
        httpCode: 503,
        message: 'Unhealthy',
        errors: ['database'],
        data: { status: 'Unhealthy', entries: { database: { status: 'Unhealthy' } } },
      },
      { status: 503, statusText: 'Service Unavailable' },
    );
    const result = await pending;
    expect(result.reachable).toBe(true);
    expect(result.status).toBe(503);
    expect(result.body).toEqual(
      expect.objectContaining({
        succeeded: false,
        data: expect.objectContaining({
          entries: { database: { status: 'Unhealthy' } },
        }),
      }),
    );
  });
});
