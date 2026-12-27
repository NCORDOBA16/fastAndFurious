import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { unwrapInterceptor } from '../http/unwrap-interceptor';
import { AuthSession } from './auth-session';
import { AuthStore } from './auth-store';

describe('AuthSession', () => {
  it('stores the in-memory token after login', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([unwrapInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    const session = TestBed.inject(AuthSession);
    const store = TestBed.inject(AuthStore);
    const httpMock = TestBed.inject(HttpTestingController);
    const pending = firstValueFrom(session.login({ userName: 'operador', password: 'x' }));
    httpMock.expectOne('/api/auth/login').flush({
      errors: null,
      message: null,
      data: { accessToken: 'tok', userName: 'operador' },
      succeeded: true,
      httpCode: 200,
    });
    await pending;
    expect(store.accessToken()).toBe('tok');
    httpMock.verify();
  });
});
