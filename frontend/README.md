# FastAndFurious.Web

Frontend Angular 22+ (Standalone, Signals, `inject()`) de la prueba Full Stack FastAndFurious.

## Requisitos

- Node.js 22.22.3+ (Angular 22)
- npm 10+

## Ejecución local

La API se espera en `http://localhost:5080`. `ng serve` usa `proxy.conf.json` para reenviar `/api` y `/health`.

```bash
cd frontend
npm install
npx ng serve
```

Abrir `http://localhost:4200/`.

Rutas:

- `/login` — inicio de sesión
- `/admision` — captura, cotización e impresión
- `/reporte` — grid paginado con filtro por remesa
- `/usuario-bloqueado` — pantalla sin navegación interna

El access token vive solo en memoria. El refresh viaja en cookie (`withCredentials`). Los reintentos de login, logout y refresh usan `authRetryMaxAttempts` y `authRetryBaseDelayMs` de `src/environments`. No hay valor por defecto silencioso en código: si faltan, la app falla al leerlos.

Al arrancar, el SPA lee `config.json` y verifica el backend de inmediato. Después repite la verificación cada `HEALTHCHECK_INTERVAL_MINUTES` minutos. Si la variable o el archivo no existen, el intervalo es **5**. En Docker/Compose, nginx escribe `config.json` al iniciar el contenedor, sin reconstruir la imagen.

La comprobación usa `GET /health/live` y `GET /health` (con `entries.database`). Si esos endpoints aún no existen, tolera `GET /health/ready`. Con el backend sano, el shell muestra **Backend activo**. Si el backend o la base de datos no están disponibles, una pantalla en español indica el estado de cada uno.

Las credenciales del usuario sembrado están en el README raíz.

## Pruebas y build

```bash
npx ng test --no-watch --coverage
npx ng build
```

El umbral de cobertura es 90% en líneas y ramas.

## Decisiones de frontend

- Carpetas orientadas a dominio: `core`, `domain`, `features`, `shared`.
- UI en español, Desktop First (1280 / 1024 / 768); formulario a dos columnas desde 1280 px.
- El cliente hace unwrap de `{ errors, message, data, succeeded, httpCode }`.
- Los errores HTTP de la API se notifican con SweetAlert2 (MIT); el sondeo de salud sigue en la pantalla de servicio no disponible.
- Cotización y venta envían `paquete` anidado, como espera la API.
- `GET /api/parametros` se lee del catálogo `{ parametros: [{ clave, valor }], rangos }`.
- Navegación con `queryParamsHandling: 'preserve'`.
- Fechas persistidas en UTC y mostradas en America/Bogota.
- Impresión HTML con `window.print`. La factura siempre va a nombre del remitente.
- En Compose, nginx sirve el SPA y reenvía `/api` y `/health` a la API.
- El monitoreo de salud del SPA usa configuración en tiempo de ejecución (`HEALTHCHECK_INTERVAL_MINUTES`, default 5).
