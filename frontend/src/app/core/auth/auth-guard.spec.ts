import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree } from '@angular/router';
import { firstValueFrom, of } from 'rxjs';
import { authGuard, guestGuard } from './auth-guard';
import { AuthSession } from './auth-session';
import { AuthStore } from './auth-store';

describe('authGuard', () => {
  it('allows navigation when a session exists', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter([])],
    });
    TestBed.inject(AuthStore).setSession('token', 'operador');
    const result = await TestBed.runInInjectionContext(() => authGuard({} as never, {} as never));
    expect(result).toBe(true);
  });

  it('redirects to login when refresh fails', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthSession, useValue: { refreshOnce: () => of(false) } },
      ],
    });
    const result = await TestBed.runInInjectionContext(() =>
      firstValueFrom(authGuard({} as never, {} as never) as never),
    );
    expect(result).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toContain('/login');
  });
});

describe('guestGuard', () => {
  it('sends authenticated users to admision', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    TestBed.inject(AuthStore).setSession('token', 'operador');
    const result = TestBed.runInInjectionContext(() => guestGuard({} as never, {} as never));
    expect(result).toBeInstanceOf(UrlTree);
  });

  it('lets anonymous users open login', () => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
    const result = TestBed.runInInjectionContext(() => guestGuard({} as never, {} as never));
    expect(result).toBe(true);
  });
});

describe('authGuard refresh', () => {
  it('allows navigation after a successful refresh', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthSession, useValue: { refreshOnce: () => of(true) } },
      ],
    });
    const result = await TestBed.runInInjectionContext(() =>
      firstValueFrom(authGuard({} as never, {} as never) as never),
    );
    expect(result).toBe(true);
  });
});
