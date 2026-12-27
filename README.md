# FastAndFurious — Admisión, liquidación y facturación

**Revisión de líder técnico:** empiece en [`docs/README.md`](docs/README.md) (plan 30/60/90, variables, inventario Azure, diagramas, ADR, trazabilidad, checklist y limitaciones).

Guía de despliegue para el evaluador: [`guides/despliegue.md`](guides/despliegue.md). Índice: [`guides/README.md`](guides/README.md). Azure SQL ya creada (reutilizar, AES-256-GCM): [`guides/azure-sql.md`](guides/azure-sql.md).

Solución Full Stack: backend hexagonal .NET 10 (Domain, Application, Infrastructure, Api), frontend Angular 22 (Standalone, Signals) y SQL Server. Persistencia Code First con EF Core.

## Requisitos

- .NET SDK 10 (`backend/global.json` apunta a 10.0.405)
- Node.js 22.22.3+ (Angular 22). En esta máquina el Node portable está en `%LOCALAPPDATA%\fastandfurious-node\node-v22.24.0-win-x64`
- Docker Desktop (SQL Server, y Compose completo)

## Credenciales sembradas

| Campo | Valor |
| --- | --- |
| Usuario | `operador` |
| Contraseña | `Operador.2026!` |

El seeder es **solo inserción**: si el usuario, una ciudad (`Codigo`) o un parámetro (`Clave`) ya existen, no se actualizan. Un cambio de IVA o tarifa en SQL Server sobrevive al reinicio.

## URLs locales

| Pieza | URL |
| --- | --- |
| API (host o Compose) | `http://localhost:5080` |
| Liveness | `GET http://localhost:5080/health/live` |
| Readiness | `GET http://localhost:5080/health/ready` |
| Salud agregada | `GET http://localhost:5080/health` |
| Swagger (`SWAGGER_ENABLED=true`) | `http://localhost:5080/swagger` |
| SPA `ng serve` | `http://localhost:4200` (proxy `/api` → `http://localhost:5080`) |
| SPA Compose (nginx) | `http://localhost:4200` (nginx reenvía `/api` a la API) |

En local HTTP use `COOKIE_SECURE=false` y `COOKIE_SAMESITE=Lax`. El refresh viaja en cookie HttpOnly. El access token vive solo en memoria del SPA.

## Cadena de conexión local

La API **no** lee una cadena en claro. Al iniciar descifra `CONNECTIONSTRING_CIPHERTEXT` con `CONNECTIONSTRING_AES_KEY`. Si falta cualquiera de las dos, o el payload/clave es inválido, el proceso termina con error. No hay clave por defecto ni fallback a `ConnectionStrings__SqlServer`.

Formato AES-256-GCM:

- `CONNECTIONSTRING_AES_KEY`: Base64 de exactamente 32 bytes.
- `CONNECTIONSTRING_CIPHERTEXT`: Base64 de `nonce (12 bytes) || ciphertext || tag (16 bytes)`.
- Texto plano: UTF-8 de la cadena SQL Server.

Cadena en claro de demo (solo para cifrar; no se inyecta en la API):

```text
Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False
```

En Compose la API usa el host `sqlserver` en lugar de `127.0.0.1`. Ese payload va en `CONNECTIONSTRING_CIPHERTEXT_DOCKER`; Compose lo copia a `CONNECTIONSTRING_CIPHERTEXT` dentro del contenedor.

Para cifrar o rotar:

```powershell
powershell -File scripts/encrypt-connection-string.ps1 -GenerateKey
powershell -File scripts/encrypt-connection-string.ps1 -Plaintext "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False" -Key "<CONNECTIONSTRING_AES_KEY>"
```

Equivalente con `dotnet` (desde `backend/`):

```powershell
dotnet run --project tools/EncryptConnectionString -- --plaintext "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False" --key "<CONNECTIONSTRING_AES_KEY>"
```

Si cambia `MSSQL_SA_PASSWORD`, regenere `CONNECTIONSTRING_CIPHERTEXT` y `CONNECTIONSTRING_CIPHERTEXT_DOCKER`.

SQL Server Developer en Docker: imagen `mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04`. En Windows use `127.0.0.1` en la cadena: `localhost` puede resolver a IPv6 (`::1`) y el puerto publicado por Compose queda en IPv4.

## Arranque Code First

La API, al iniciar:

1. Espera a que SQL Server acepte conexiones.
2. Aplica `Database.Migrate()` (nunca `EnsureCreated()`).
3. Ejecuta el seed **insert-only**.
4. Verifica migraciones aplicadas, usuario sembrado, 32 ciudades, parámetros, rangos y `SEQUENCE RemesaSeq START WITH 1000001`.
5. Marca readiness. `GET /health/ready` responde 200 solo después de esa verificación y si SQL Server sigue alcanzable. `GET /health/live` responde 200 si el proceso está arriba, sin consultar la base. `GET /health` devuelve el reporte agregado, incluida la base de datos.

```powershell
copy .env.example .env
docker compose -f docker-compose.yml up -d sqlserver
```

Espere a que el healthcheck de `sqlserver` quede healthy.

Para generar o aplicar migraciones a mano:

```powershell
cd backend
dotnet tool restore
# Las herramientas EF descifran CONNECTIONSTRING_CIPHERTEXT; cargue .env o exporte esas variables.
dotnet ef migrations add InitialCreate --project src/FastAndFurious.Infrastructure --startup-project src/FastAndFurious.Api
dotnet ef database update --project src/FastAndFurious.Infrastructure --startup-project src/FastAndFurious.Api
```

La migración inicial crea `SEQUENCE dbo.RemesaSeq START WITH 1000001`. El primer número persistido es **1000001**. Un rechazo de negocio no pide consecutivo.

## Ejecutar la API en el host

```powershell
copy .env.example .env
$env:ASPNETCORE_ENVIRONMENT="Development"
cd backend
dotnet run --project src/FastAndFurious.Api
```

Variables obligatorias (sin default silencioso): `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `AUTH_RETRY_MAX_ATTEMPTS`, `AUTH_RETRY_BASE_DELAY_MS`, `CONNECTIONSTRING_CIPHERTEXT`, `CONNECTIONSTRING_AES_KEY`.

- Swagger: `SWAGGER_ENABLED=true`. Si la variable no existe, Swagger queda apagado.
- Liveness anónimo: `GET http://localhost:5080/health/live`.
- Readiness anónimo: `GET http://localhost:5080/health/ready`.
- Salud agregada: `GET http://localhost:5080/health`.

## Ejecutar el frontend

```powershell
$env:PATH = "$env:LOCALAPPDATA\fastandfurious-node\node-v22.24.0-win-x64;$env:PATH"
cd frontend
npm install
npx ng serve
```

Abrir `http://localhost:4200/login?demo=1` y comprobar que el query param se conserva al navegar.

El SPA verifica el backend al iniciar y luego cada `HEALTHCHECK_INTERVAL_MINUTES` minutos (default **5** si la variable no existe). En `ng serve` el valor sale de `frontend/public/config.json`. En Compose, la variable se inyecta al contenedor SPA y nginx genera `config.json` en runtime.

## Compose completo (SQL Server + API + SPA)

```powershell
copy .env.example .env
docker compose -f docker-compose.yml up --build
```

- SPA: `http://localhost:4200`
- API: `http://localhost:5080`
- Swagger de demo: `SWAGGER_ENABLED=true` en `.env`

nginx del SPA publica el mismo origen y reenvía `/api`, `/health` y `/swagger` a la API, de modo que la cookie de refresh funciona con `SameSite=Lax`. `HEALTHCHECK_INTERVAL_MINUTES` en el servicio `spa` controla cada cuántos minutos el frontend vuelve a consultar la salud del backend.

## Contrato HTTP (Response Pattern)

Todas las respuestas JSON:

```json
{ "errors": [], "message": "OK", "data": {}, "succeeded": true, "httpCode": 200 }
```

Rutas estables:

- `POST /api/auth/login`, `POST /api/auth/refresh`, `POST /api/auth/logout`
- `GET /api/ciudades`, `GET /api/parametros`
- `POST /api/cotizaciones`, `POST /api/ventas`, `GET /api/ventas?page=&pageSize=&remesa=`
- `GET /api/ventas/{id}`
- `GET /health/live`, `GET /health/ready`, `GET /health`

Login devuelve el access token en `data`. El refresh va en cookie HttpOnly.

Cotización y venta esperan `paquete: { largoM, anchoM, altoM, pesoKg, valorDeclarado }`. El backend ignora totales del cliente y recalcula.

## Saga de demostración (adaptador local)

Si Service Bus no está disponible, `LocalEventPublisher` escribe `venta-registrada` en stdout (JSON Lines) y **encola** la coreografía local. La venta responde 201 sin esperar PDF ni DIAN.

Flujo:

1. Worker PDF stub genera `saga-data/pdfs/{remesa}.pdf` y publica `pdf-generado`.
2. Stub DIAN publica `factura-validada`.
3. Stub de notificación registra `notificacion-enviada`.
4. Auditoría de saga deja constancia de la remesa.

Idempotencia: la clave es **remesa + etapa**. Un reintento no vuelve a generar el PDF ni a marcar de nuevo la etapa.

Reintentos: `SAGA_MAX_ATTEMPTS` (demo: 3). Si la etapa agota intentos, el evento va a DLQ en `saga-data/dlq/` y se escribe una línea `saga-dlq` en stdout. Para forzar el camino DLQ: `SAGA_FORCE_FAIL_STAGE=dian`.

En Azure el mismo contrato se sustituye por Service Bus topics + Blob versionado. El runtime local documenta este emulador de archivos.

Los logs de autenticación salen en stdout y en `auth-logs/yyyy-MM-dd.txt` (UTC).

## Terraform Azure (demo)

El runtime Azure se declara en [`terraform/`](terraform/README.md): root module, estado local, un ambiente demo. El módulo **reutiliza** la Azure SQL existente (`sql-fastandfurious-dev` / `FastAndFurious`); no crea otra base. Guía: [`guides/terraform.md`](guides/terraform.md) y [`guides/azure-sql.md`](guides/azure-sql.md). Inventario vivo (FQDN, ACR, Container Apps): [`docs/inventario-recursos.md`](docs/inventario-recursos.md). No aplicar ni destruir durante una revisión salvo autorización explícita.

## Pruebas y cobertura

Backend (NUnit, `Assert.That`, umbral 90% líneas y ramas):

```powershell
cd backend
dotnet test FastAndFurious.slnx
cd ..
powershell -File scripts/check-backend-coverage.ps1
```

Casos oficiales: filtro `Category=Oficial`. Deben pasar al 100%.

Frontend:

```powershell
cd frontend
npx ng test --no-watch --coverage
npx ng build
```

El builder de Angular falla si líneas o ramas bajan de 90%.

## Verificar parametrización en vivo

1. Arranque la API y confirme seed (`GET /health/ready`) y el reporte agregado (`GET /health`).
2. En SQL Server: `UPDATE Parametros SET Valor = 0.05 WHERE Clave = 'IvaTasa';`
3. Reinicie la API.
4. `GET /api/parametros` debe devolver `0.05`. El seeder no restaura `0.19`.
5. Cotice de nuevo: el IVA usa la tasa vigente.

## Justificación de arquitectura

- **Hexagonal**: el dominio liquida sin EF ni HTTP. Los casos de uso (`IUseCase`) orquestan puertos. Infrastructure adapta SQL Server, JWT, logs y el bus.
- **SQL Server + EF Core**: un solo ORM, Code First, `SEQUENCE` para el consecutivo y seed insert-only para que el evaluador cambie tarifas en BD.
- **JWT + refresh en cookie**: access de 15 min en memoria; refresh de un solo uso, 8 h, hasheado. Polly solo en login/logout/refresh.
- **Response Pattern**: un único contrato de error para Swagger, interceptor Angular y el evaluador.
- **Angular 22 Signals**: cotización remota con debounce; query params preservados; Desktop First.
- **Docker**: un Dockerfile por app; Compose levanta SQL Server, API y SPA/nginx.
- **Saga mínima**: la venta es síncrona; PDF, DIAN stub y notificación son coreografía. Localmente hay un adaptador de archivos; en Azure, Service Bus + Blob.
- **Anexo 2**: el diseño AWS (Fargate, RDS PostgreSQL, SQS, S3) vive en `arquitectura-aws-devops/` y no sustituye el runtime Azure de la prueba.
