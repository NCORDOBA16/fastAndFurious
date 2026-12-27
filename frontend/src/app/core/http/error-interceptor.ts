import { HttpErrorResponse, HttpEvent, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, Observable, switchMap, throwError, timer } from 'rxjs';
import { retry } from 'rxjs';
import { ApiClientError, isUserBlockedPayload } from '../../domain/models/api-response.model';
import { AuthSession } from '../auth/auth-session';
import { AuthStore } from '../auth/auth-store';
import { RetryConfig } from '../config/retry-config';
import { isAuthAnonymousUrl, isAuthRetryUrl, skipsErrorNotification } from './api-url';
import { ErrorNotification } from './error-notification';

function statusOf(error: unknown): number {
  if (error instanceof ApiClientError) {
    return error.httpCode;
  }
  if (error instanceof HttpErrorResponse) {
    return error.status;
  }
  return 0;
}

function blockedOf(error: unknown): boolean {
  if (error instanceof ApiClientError) {
    return error.httpCode === 403 && isUserBlockedPayload(error.errors, error.message);
  }
  if (error instanceof HttpErrorResponse) {
    const body = error.error as { errors?: unknown; message?: string | null } | null;
    return error.status === 403 && isUserBlockedPayload(body?.errors, body?.message ?? error.message);
  }
  return false;
}

function isTransient(error: unknown): boolean {
  const status = statusOf(error);
  return status === 0 || status >= 500;
}

function withBearer(req: HttpRequest<unknown>, token: string | null): HttpRequest<unknown> {
  if (!token) {
    return req;
  }
  return req.clone({ setHeaders: { Authorization: `Bearer ${token}` } });
}

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(AuthSession);
  const store = inject(AuthStore);
  const retryConfig = inject(RetryConfig);
  const notifications = inject(ErrorNotification);
  const { maxAttempts, baseDelayMs } = retryConfig.settings;
  const notified = new WeakSet<object>();

  const notify = (request: HttpRequest<unknown>, error: unknown): void => {
    if (skipsErrorNotification(request.url) || blockedOf(error)) {
      return;
    }
    if (error && typeof error === 'object') {
      if (notified.has(error)) {
        return;
      }
      notified.add(error);
    }
    queueMicrotask(() => notifications.showHttpError(error));
  };

  const handleError = (request: HttpRequest<unknown>, error: unknown): Observable<HttpEvent<unknown>> => {
    if (blockedOf(error)) {
      void session.goToBlocked();
      return throwError(() => error);
    }

    const status = statusOf(error);
    const alreadyRetried = request.headers.has('X-Retry-After-Refresh');
    if (status === 401 && !isAuthAnonymousUrl(request.url) && !alreadyRetried) {
      return session.refreshOnce().pipe(
        switchMap((ok) => {
          if (!ok) {
            void session.goToLogin();
            notify(request, error);
            return throwError(() => error);
          }
          const retried = withBearer(request, store.accessToken()).clone({
            setHeaders: { 'X-Retry-After-Refresh': '1' },
          });
          return next(retried).pipe(catchError((retryError: unknown) => handleError(retried, retryError)));
        }),
      );
    }

    if (status === 401 && !isAuthAnonymousUrl(request.url)) {
      void session.goToLogin();
    }

    notify(request, error);
    return throwError(() => error);
  };

  const withAuthRetry = (source: Observable<HttpEvent<unknown>>): Observable<HttpEvent<unknown>> => {
    if (!isAuthRetryUrl(req.url)) {
      return source;
    }
    return source.pipe(
      retry({
        count: Math.max(0, maxAttempts - 1),
        delay: (error, retryIndex) => {
          const status = statusOf(error);
          if (status === 401 || status === 403 || !isTransient(error)) {
            throw error;
          }
          return timer(baseDelayMs * 2 ** Math.max(0, retryIndex - 1));
        },
      }),
    );
  };

  return withAuthRetry(next(req)).pipe(catchError((error: unknown) => handleError(req, error)));
};
