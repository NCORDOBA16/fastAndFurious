import { inject, Service } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, finalize, map, Observable, of, shareReplay, tap, throwError } from 'rxjs';
import { LoginRequest } from '../../domain/models/auth.model';
import { AuthApi } from './auth-api';
import { AuthStore } from './auth-store';

@Service()
export class AuthSession {
  private readonly api = inject(AuthApi);
  private readonly store = inject(AuthStore);
  private readonly router = inject(Router);
  private refreshInFlight: Observable<boolean> | null = null;

  login(request: LoginRequest): Observable<void> {
    return this.api.login(request).pipe(
      tap((result) => {
        if (!result.accessToken) {
          throw new Error('La API no devolvió un access token.');
        }
        this.store.setSession(result.accessToken, result.userName || request.userName);
      }),
      map(() => undefined),
    );
  }

  refreshOnce(): Observable<boolean> {
    if (!this.refreshInFlight) {
      this.refreshInFlight = this.api.refresh().pipe(
        tap((result) => {
          if (!result.accessToken) {
            throw new Error('Refresh sin access token.');
          }
          this.store.setSession(result.accessToken, result.userName || this.store.userName() || '');
        }),
        map(() => true),
        catchError(() => {
          this.store.clearSession();
          return of(false);
        }),
        finalize(() => {
          this.refreshInFlight = null;
        }),
        shareReplay(1),
      );
    }
    return this.refreshInFlight;
  }

  logout(): Observable<void> {
    return this.api.logout().pipe(
      catchError((error: unknown) => throwError(() => error)),
      finalize(() => this.store.clearSession()),
      map(() => undefined),
    );
  }

  async goToLogin(): Promise<void> {
    this.store.clearSession();
    await this.router.navigate(['/login'], { queryParamsHandling: 'preserve' });
  }

  async goToBlocked(): Promise<void> {
    this.store.clearSession();
    await this.router.navigate(['/usuario-bloqueado'], { queryParamsHandling: 'preserve' });
  }
}
