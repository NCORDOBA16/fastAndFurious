import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { apiUrl, setApiBaseUrl } from '../http/api-url';
import {
  DEFAULT_HEALTHCHECK_INTERVAL_MINUTES,
  parseHealthcheckIntervalMinutes,
  readApiBaseUrl,
  readHealthcheckIntervalMinutes,
  RuntimeConfig,
} from './runtime-config';

describe('RuntimeConfig', () => {
  let service: RuntimeConfig;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(RuntimeConfig);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    setApiBaseUrl('');
  });

  it('defaults the healthcheck interval to 5 minutes when the variable is missing', async () => {
    expect(service.healthcheckIntervalMinutes()).toBe(DEFAULT_HEALTHCHECK_INTERVAL_MINUTES);
    expect(parseHealthcheckIntervalMinutes(undefined)).toBe(5);
    expect(parseHealthcheckIntervalMinutes(null)).toBe(5);
    expect(parseHealthcheckIntervalMinutes('')).toBe(5);
    expect(readHealthcheckIntervalMinutes(null)).toBe(5);
    expect(readHealthcheckIntervalMinutes({})).toBe(5);

    const pending = service.load();
    httpMock.expectOne('/config.json').flush({});
    await pending;
    expect(service.healthcheckIntervalMinutes()).toBe(5);
  });

  it('reads HEALTHCHECK_INTERVAL_MINUTES from runtime config', async () => {
    expect(parseHealthcheckIntervalMinutes('2')).toBe(2);
    expect(readHealthcheckIntervalMinutes({ HEALTHCHECK_INTERVAL_MINUTES: '7' })).toBe(7);
    expect(parseHealthcheckIntervalMinutes(0)).toBe(5);
    expect(parseHealthcheckIntervalMinutes('nope')).toBe(5);

    const pending = service.load();
    httpMock.expectOne('/config.json').flush({ healthcheckIntervalMinutes: 3 });
    await pending;
    expect(service.healthcheckIntervalMinutes()).toBe(3);
  });

  it('keeps the default interval when config.json cannot be loaded', async () => {
    const pending = service.load();
    httpMock.expectOne('/config.json').flush('missing', { status: 404, statusText: 'Not Found' });
    await pending;
    expect(service.healthcheckIntervalMinutes()).toBe(5);
    expect(service.apiBaseUrl()).toBe('');
    expect(apiUrl('/api/ciudades')).toBe('/api/ciudades');
  });

  it('reads apiBaseUrl from runtime config so Azure SPA calls the public API', async () => {
    expect(readApiBaseUrl(null)).toBe('');
    expect(readApiBaseUrl({})).toBe('');
    expect(readApiBaseUrl({ API_BASE_URL: 'https://ca-faf-demo-api.example.azurecontainerapps.io/' })).toBe(
      'https://ca-faf-demo-api.example.azurecontainerapps.io',
    );
    expect(readApiBaseUrl({ apiBaseUrl: 'not-a-url' })).toBe('');

    const pending = service.load();
    httpMock.expectOne('/config.json').flush({
      healthcheckIntervalMinutes: 5,
      apiBaseUrl: 'https://ca-faf-demo-api.example.azurecontainerapps.io',
    });
    await pending;
    expect(service.apiBaseUrl()).toBe('https://ca-faf-demo-api.example.azurecontainerapps.io');
    expect(apiUrl('/health/live')).toBe('https://ca-faf-demo-api.example.azurecontainerapps.io/health/live');
    expect(apiUrl('api/auth/login')).toBe('https://ca-faf-demo-api.example.azurecontainerapps.io/api/auth/login');
  });
});
