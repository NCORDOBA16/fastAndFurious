import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideRouter } from '@angular/router';
import { routes } from './app.routes';
import { RuntimeConfig } from './core/config/runtime-config';
import { HealthMonitor } from './core/health/health-monitor';
import { authInterceptor } from './core/http/auth-interceptor';
import { errorInterceptor } from './core/http/error-interceptor';
import { unwrapInterceptor } from './core/http/unwrap-interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor, errorInterceptor, unwrapInterceptor])),
    provideAppInitializer(async () => {
      const runtime = inject(RuntimeConfig);
      const monitor = inject(HealthMonitor);
      await runtime.load();
      await monitor.start();
    }),
  ],
};
