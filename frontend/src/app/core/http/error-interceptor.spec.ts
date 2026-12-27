import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { AuthStore } from '../auth/auth-store';
import { errorInterceptor } from './error-interceptor';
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

describe('errorInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let store: AuthStore;
  let router: Router;

  beforeEach(() => {
    fire.mockClear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([errorInterceptor, unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AuthStore);
    router = TestBed.inject(Router);
    store.setSession('expired', 'operador');
  });

  afterEach(() => httpMock.verify());

  async function expectAlert(): Promise<void> {
    await vi.waitFor(() => expect(fire).toHaveBeenCalled());
  }

  it('refreshes once after 401 and retries the original request', async () => {
    const pending = new Promise<unknown>((resolve, reject) => {
      http.get('/api/ciudades').subscribe({ next: resolve, error: reject });
    });

    httpMock.expectOne('/api/ciudades').flush(
      { errors: null, message: 'expirado', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );

    const refresh = httpMock.expectOne('/api/auth/refresh');
    expect(refresh.request.withCredentials).toBe(true);
    refresh.flush({
      errors: null,
      message: null,
      data: { accessToken: 'nuevo', userName: 'operador' },
      succeeded: true,
      httpCode: 200,
    });

    const retried = httpMock.expectOne('/api/ciudades');
    expect(retried.request.headers.get('Authorization')).toBe('Bearer nuevo');
    retried.flush({
      errors: null,
      message: null,
      data: [],
      succeeded: true,
      httpCode: 200,
    });

    await expect(pending).resolves.toEqual([]);
    expect(store.accessToken()).toBe('nuevo');
    await Promise.resolve();
    expect(fire).not.toHaveBeenCalled();
  });

  it('clears session and navigates to blocked page on 403 USER_BLOCKED', async () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const pending = new Promise<unknown>((resolve, reject) => {
      http.get('/api/ventas').subscribe({ next: resolve, error: reject });
    });

    httpMock.expectOne('/api/ventas').flush(
      { errors: ['USER_BLOCKED'], message: 'USER_BLOCKED', data: null, succeeded: false, httpCode: 403 },
      { status: 403, statusText: 'Forbidden' },
    );

    await expect(pending).rejects.toBeTruthy();
    expect(store.isAuthenticated()).toBe(false);
    expect(navigate).toHaveBeenCalled();
    expect(navigate.mock.calls[0][0]).toEqual(['/usuario-bloqueado']);
    await Promise.resolve();
    expect(fire).not.toHaveBeenCalled();
  });

  it('does not retry login on 401', async () => {
    const pending = new Promise<unknown>((resolve, reject) => {
      http.post('/api/auth/login', {}).subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/api/auth/login').flush(
      { errors: null, message: 'credenciales', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    await expect(pending).rejects.toBeTruthy();
    httpMock.expectNone('/api/auth/refresh');
    await expectAlert();
    expect(fire.mock.calls[0][0]).toEqual(expect.objectContaining({ title: 'No autorizado' }));
  });

  it('shows the unwrapped message after a failed refresh', async () => {
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    const pending = new Promise<unknown>((resolve, reject) => {
      http.get('/api/parametros').subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/api/parametros').flush(
      { errors: ['token'], message: 'La sesión expiró.', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    httpMock.expectOne('/api/auth/refresh').flush(
      { errors: null, message: 'no', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    await expect(pending).rejects.toBeTruthy();
    expect(navigate).toHaveBeenCalled();
    await expectAlert();
    expect(fire).toHaveBeenCalledTimes(1);
    expect(String(fire.mock.calls[0][0]['html'])).toContain('La sesión expiró.');
    expect(String(fire.mock.calls[0][0]['html'])).toContain('token');
  });

  it('notifies 400, 403, 404, 422, 500 and network failures', async () => {
    const cases: Array<{ url: string; status: number; body: Record<string, unknown>; title: string }> = [
      { url: '/api/a', status: 400, body: { errors: ['campo'], message: 'inválido', data: null, succeeded: false, httpCode: 400 }, title: 'Solicitud inválida' },
      { url: '/api/b', status: 403, body: { errors: null, message: 'sin permiso', data: null, succeeded: false, httpCode: 403 }, title: 'Acceso denegado' },
      { url: '/api/c', status: 404, body: { errors: null, message: 'no existe', data: null, succeeded: false, httpCode: 404 }, title: 'No encontrado' },
      { url: '/api/d', status: 422, body: { errors: ['peso'], message: 'regla', data: null, succeeded: false, httpCode: 422 }, title: 'Datos no válidos' },
      { url: '/api/e', status: 500, body: { errors: null, message: 'interno', data: null, succeeded: false, httpCode: 500 }, title: 'Error del servidor' },
    ];

    for (const item of cases) {
      fire.mockClear();
      const pending = new Promise<unknown>((resolve, reject) => {
        http.get(item.url).subscribe({ next: resolve, error: reject });
      });
      httpMock.expectOne(item.url).flush(item.body, { status: item.status, statusText: 'Error' });
      await expect(pending).rejects.toBeTruthy();
      await expectAlert();
      expect(fire.mock.calls[0][0]).toEqual(expect.objectContaining({ title: item.title }));
    }

    fire.mockClear();
    const network = new Promise<unknown>((resolve, reject) => {
      http.get('/api/red').subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/api/red').error(new ProgressEvent('error'));
    await expect(network).rejects.toBeTruthy();
    await expectAlert();
    expect(fire.mock.calls[0][0]).toEqual(expect.objectContaining({ title: 'Sin conexión' }));
  });

  it('does not SweetAlert health poll failures or successful responses', async () => {
    const health = new Promise<unknown>((resolve, reject) => {
      http.get('/health/live').subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/health/live').error(new ProgressEvent('error'));
    await expect(health).rejects.toBeTruthy();
    await Promise.resolve();
    expect(fire).not.toHaveBeenCalled();

    const ok = new Promise<unknown>((resolve, reject) => {
      http.get('/api/ciudades').subscribe({ next: resolve, error: reject });
    });
    httpMock.expectOne('/api/ciudades').flush({
      errors: null,
      message: null,
      data: [],
      succeeded: true,
      httpCode: 200,
    });
    await expect(ok).resolves.toEqual([]);
    await Promise.resolve();
    expect(fire).not.toHaveBeenCalled();
  });
});
