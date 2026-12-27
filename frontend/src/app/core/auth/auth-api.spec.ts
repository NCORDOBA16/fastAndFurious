import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { AuthApi } from './auth-api';

describe('AuthApi', () => {
  it('posts login with credentials', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(AuthApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(api.login({ userName: 'a', password: 'b' }));
    const req = httpMock.expectOne('/api/auth/login');
    expect(req.request.withCredentials).toBe(true);
    req.flush({ accessToken: 't', userName: 'a' });
    await expect(pending).resolves.toEqual({ accessToken: 't', userName: 'a', expiresInSeconds: 900 });
    httpMock.verify();
  });

  it('posts refresh and logout with credentials', async () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    const api = TestBed.inject(AuthApi);
    const httpMock = TestBed.inject(HttpTestingController);
    const refresh = firstValueFrom(api.refresh());
    const refreshReq = httpMock.expectOne('/api/auth/refresh');
    expect(refreshReq.request.withCredentials).toBe(true);
    refreshReq.flush({ accessToken: 'r', userName: 'a' });
    await refresh;
    const logout = firstValueFrom(api.logout());
    const logoutReq = httpMock.expectOne('/api/auth/logout');
    expect(logoutReq.request.withCredentials).toBe(true);
    logoutReq.flush({});
    await logout;
    httpMock.verify();
  });
});
