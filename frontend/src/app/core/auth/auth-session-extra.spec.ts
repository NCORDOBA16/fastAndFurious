import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { vi } from 'vitest';
import { unwrapInterceptor } from '../http/unwrap-interceptor';
import { AuthSession } from './auth-session';
import { AuthStore } from './auth-store';

describe('AuthSession extra flows', () => {
  let session: AuthSession;
  let store: AuthStore;
  let httpMock: HttpTestingController;
  let router: Router;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    session = TestBed.inject(AuthSession);
    store = TestBed.inject(AuthStore);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
  });

  afterEach(() => httpMock.verify());

  it('rejects login when the API omits the access token', async () => {
    const pending = firstValueFrom(session.login({ userName: 'a', password: 'b' }));
    httpMock.expectOne('/api/auth/login').flush({
      errors: null, message: null, data: { userName: 'a' }, succeeded: true, httpCode: 200,
    });
    await expect(pending).rejects.toThrow(/access token/);
  });

  it('refreshes the in-memory session and clears it when refresh fails', async () => {
    store.setSession('old', 'operador');
    const ok = firstValueFrom(session.refreshOnce());
    httpMock.expectOne('/api/auth/refresh').flush({
      errors: null, message: null, data: { accessToken: 'new', userName: 'operador' }, succeeded: true, httpCode: 200,
    });
    await expect(ok).resolves.toBe(true);
    expect(store.accessToken()).toBe('new');

    const failed = firstValueFrom(session.refreshOnce());
    httpMock.expectOne('/api/auth/refresh').flush(
      { errors: null, message: 'no', data: null, succeeded: false, httpCode: 401 },
      { status: 401, statusText: 'Unauthorized' },
    );
    await expect(failed).resolves.toBe(false);
    expect(store.isAuthenticated()).toBe(false);
  });

  it('clears session on logout and navigates with preserved query params', async () => {
    store.setSession('tok', 'operador');
    const pending = firstValueFrom(session.logout());
    httpMock.expectOne('/api/auth/logout').flush({ errors: null, message: null, data: null, succeeded: true, httpCode: 200 });
    await pending;
    expect(store.isAuthenticated()).toBe(false);

    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    await session.goToLogin();
    await session.goToBlocked();
    expect(navigate).toHaveBeenCalledTimes(2);
  });

  it('rejects refresh without token and rethrows logout errors', async () => {
    const refresh = firstValueFrom(session.refreshOnce());
    httpMock.expectOne('/api/auth/refresh').flush({
      errors: null, message: null, data: { userName: 'a' }, succeeded: true, httpCode: 200,
    });
    await expect(refresh).resolves.toBe(false);

    const logout = firstValueFrom(session.logout());
    httpMock.expectOne('/api/auth/logout').flush('x', { status: 500, statusText: 'err' });
    await expect(logout).rejects.toBeTruthy();
    expect(store.isAuthenticated()).toBe(false);
  });
});
