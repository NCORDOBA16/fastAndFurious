# ADR-006 — Angular 22 Standalone y Signals

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** RT-05, RT-06, HT-05, P-08 A, P-34 A, P-35 A

## Contexto

El enunciado pide Angular 22+. La formalización cerró Standalone, Signals, unwrap, query params, Desktop First, UI en español, fechas America/Bogota.

## Decisión

- Componentes standalone, `inject()`, rutas lazy en `app.routes.ts`.
- Estado de sesión y admisión con `signal` / `computed` / `effect` (`AuthStore`, `AdmisionStore`).
- Cotización remota con debounce hacia `POST /api/cotizaciones`.
- Interceptors: unwrap del wrapper, Bearer, errores, un refresh ante 401.
- `queryParamsHandling: 'preserve'` en navegaciones de login, shell y bloqueo.
- Persistencia UTC; pipe de display Bogota.
- Impresión HTML + `window.print`.
- Desktop First 1280 / 1024 / 768.

## Alternativas rechazadas

- **NgModules clásicos:** Angular 22 favorece standalone.
- **NgRx:** exceso para un operador y dos pantallas.
- **Calcular totales solo en el cliente:** viola cero confianza; el cliente muestra lo que devuelve la API.
- **Mobile First:** P-08 A cerró Desktop First.

## Consecuencias

- El access token se pierde al recargar; el refresh cookie + `refreshOnce` reconstruye sesión.
- Reintentos del SPA van compilados en `environment`, no en env de contenedor.
- nginx o `API_BASE_URL` deciden si las llamadas son same-origin.

## Evidencia

- `frontend/src/app/app.routes.ts`
- `frontend/src/app/features/admision/admision-store.ts`
- `frontend/src/app/core/http/unwrap-interceptor.ts`
- `frontend/package.json` (`@angular/core` ^22.3.0)

## Cómo desafiar

Abrir `/login?demo=1`, autenticar, confirmar que `demo=1` sigue en la URL.
