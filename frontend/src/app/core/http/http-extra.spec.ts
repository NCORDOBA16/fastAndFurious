import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { AuthStore } from '../auth/auth-store';
import {
  apiUrl,
  isAuthAnonymousUrl,
  isAuthRetryUrl,
  isHealthPollUrl,
  setApiBaseUrl,
  skipsErrorNotification,
} from './api-url';
import { errorInterceptor } from './error-interceptor';
import { normalizeCiudades, normalizeVenta, normalizeVentasPage } from './payload-normalizer';
import { unwrapInterceptor } from './unwrap-interceptor';

const fire = vi.hoisted(() =>
  vi.fn<(options: Record<string, unknown>) => Promise<{ isConfirmed: boolean }>>(() =>
    Promise.resolve({ isConfirmed: true }),
  ),
);

vi.mock('sweetalert2', () => ({
  default: {
    fire,
  },
}));

describe('http extras', () => {
  it('builds api urls and detects auth endpoints', () => {
    expect(apiUrl('api/ciudades')).toContain('/api/ciudades');
    setApiBaseUrl('https://api.example.test/');
    expect(apiUrl('/api/ciudades')).toBe('https://api.example.test/api/ciudades');
    setApiBaseUrl('');
    expect(isAuthRetryUrl('/api/auth/logout')).toBe(true);
    expect(isAuthRetryUrl('https://api.example.test/api/auth/logout')).toBe(true);
    expect(isAuthAnonymousUrl('/api/auth/refresh')).toBe(true);
    expect(isAuthAnonymousUrl('/api/ventas')).toBe(false);
    expect(isHealthPollUrl('/health/live')).toBe(true);
    expect(skipsErrorNotification('/api/auth/refresh')).toBe(true);
    expect(skipsErrorNotification('/config.json')).toBe(true);
  });

  it('normalizes cities, sales and pascal case ventas', () => {
    expect(normalizeCiudades({ items: [{ Codigo: '1', Nombre: 'Leticia', Departamento: 'Amazonas' }] })[0].nombre).toBe('Leticia');
    expect(normalizeVentasPage([{ id: '1', remesa: 9 }], 1, 10).items[0].numeroRemesa).toBe(9);
    expect(normalizeVenta({ Id: 'x', NumeroRemesa: 1000001, Remitente: { PrimerNombre: 'Ana' } }).remitente.primerNombre).toBe('Ana');
  });

  it('retries login on 500 and then succeeds', async () => {
    fire.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([errorInterceptor, unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    const http = TestBed.inject(HttpClient);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = new Promise<unknown>((resolve, reject) => {
      http.post('/api/auth/login', {}).subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/api/auth/login').flush('fail', { status: 500, statusText: 'Server' });
    await new Promise((resolve) => setTimeout(resolve, 250));
    httpMock.expectOne('/api/auth/login').flush({
      errors: null, message: null, data: { accessToken: 't' }, succeeded: true, httpCode: 200,
    });
    await expect(pending).resolves.toEqual({ accessToken: 't' });
    await Promise.resolve();
    expect(fire).not.toHaveBeenCalled();
    httpMock.verify();
  });

  it('sends the user to login when refresh after 401 fails', async () => {
    fire.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([errorInterceptor, unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    const http = TestBed.inject(HttpClient);
    const httpMock = TestBed.inject(HttpTestingController);
    const store = TestBed.inject(AuthStore);
    const router = TestBed.inject(Router);
    store.setSession('expired', 'operador');
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const pending = new Promise<unknown>((resolve, reject) => {
      http.get('/api/parametros').subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/api/parametros').flush(
      { errors: null, message: 'expirado', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    httpMock.expectOne('/api/auth/refresh').flush(
      { errors: null, message: 'no', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    await expect(pending).rejects.toBeTruthy();
    expect(navigate).toHaveBeenCalled();
    await vi.waitFor(() => expect(fire).toHaveBeenCalledTimes(1));
    httpMock.verify();
  });
});
