import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { map } from 'rxjs';
import { AuthSession } from './auth-session';
import { AuthStore } from './auth-store';

export const authGuard: CanActivateFn = () => {
  const store = inject(AuthStore);
  const session = inject(AuthSession);
  const router = inject(Router);

  if (store.isAuthenticated()) {
    return true;
  }

  return session.refreshOnce().pipe(
    map((ok) =>
      ok
        ? true
        : router.createUrlTree(['/login'], {
            queryParams: router.routerState.snapshot.root.queryParams,
          }),
    ),
  );
};

export const guestGuard: CanActivateFn = () => {
  const store = inject(AuthStore);
  const router = inject(Router);
  if (store.isAuthenticated()) {
    return router.createUrlTree(['/admision'], {
      queryParams: router.routerState.snapshot.root.queryParams,
    });
  }
  return true;
};
