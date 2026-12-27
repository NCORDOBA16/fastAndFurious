# Cómo ejecutar, probar y verificar

Guía corta para el revisor. El paso a paso largo sigue en [`guides/despliegue.md`](../guides/despliegue.md). Aquí se privilegia evidencia y comandos.

Trabaje desde `C:\FastAndFurious`. Los comandos `dotnet` de backend van **desde `backend/`** (`global.json` fija SDK `10.0.405`, `rollForward: latestFeature`).

## 1. Prerrequisitos

| Herramienta | Uso |
| --- | --- |
| Docker Desktop | Compose y SQL Server |
| .NET SDK 10 | API, tests, cifrado |
| Node.js 22.22.3+ | Angular 22. En esta máquina: `%LOCALAPPDATA%\fastandfurious-node\node-v22.24.0-win-x64` |
| Terraform `>= 1.14.0, < 2.0.0` | Solo `fmt` / `validate`. El `terraform` del PATH puede ser 1.13.2; el portable 1.17.3 está en `%LOCALAPPDATA%\fastandfurious-terraform` |

## 2. Credenciales sembradas

| Campo | Valor |
| --- | --- |
| Usuario | `operador` |
| Contraseña | `Operador.2026!` |

Origen: `backend/src/FastAndFurious.Infrastructure/Seed/SeedCatalog.cs`. También README raíz y `SEED_USERNAME` / `SEED_PASSWORD`.

El seed es **solo inserción**. Si el usuario ya existe, no actualiza el hash. `StartupVerifier` exige que el hash coincida con `SEED_PASSWORD` (o el default). Cambiar `SEED_PASSWORD` después del primer seed **rompe readiness**.

No use aquí la contraseña de Azure SQL `adminDB`.

## 3. Arranque local

```powershell
copy .env.example .env
docker compose -f docker-compose.yml up --build
```

Espere healthy: `fastandfurious-sqlserver` → `fastandfurious-api` → `fastandfurious-spa`.

| Pieza | URL |
| --- | --- |
| SPA | http://localhost:4200 |
| API | http://localhost:5080 |
| Swagger | http://localhost:5080/swagger |
| Live | http://localhost:5080/health/live |
| Ready | http://localhost:5080/health/ready |
| Health | http://localhost:5080/health |

Host sin Docker para API/SPA: SQL Server sigue haciendo falta (`docker compose ... up -d sqlserver`). Luego `dotnet run --project src/FastAndFurious.Api` y `npx ng serve`. Detalle: README raíz.

Variables: [variables-y-secretos.md](variables-y-secretos.md). En HTTP local: `COOKIE_SECURE=false`, `COOKIE_SAMESITE=Lax`.

## 4. Azure ya desplegado

No hace falta apply para revisar el demo vivo.

| Pieza | URL |
| --- | --- |
| SPA | https://ca-faf-demo-spa.icypond-15519cda.eastus.azurecontainerapps.io |
| API | https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io |
| Swagger | https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io/swagger |
| Ready | https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io/health/ready |

El 27-dic-2026 esos health y Swagger respondieron 200. Login con el usuario sembrado.

Cookie Azure: `SameSite=None; Secure`. El SPA llama al FQDN de la API (`config.json` → `apiBaseUrl`).

## 5. Health

Anónimos. Cuerpo con Response Pattern.

```powershell
Invoke-WebRequest http://localhost:5080/health/live -UseBasicParsing
Invoke-WebRequest http://localhost:5080/health/ready -UseBasicParsing
Invoke-WebRequest http://localhost:5080/health -UseBasicParsing
```

| Ruta | 200 cuando |
| --- | --- |
| `/health/live` | El proceso responde. No consulta SQL. `data.status = live` |
| `/health/ready` | SQL alcanzable **y** migrate/seed/verify OK. `data.status = ready` |
| `/health` | Agregado: `self`, `database`, `startup` |

Compose usa `/health/ready` como healthcheck de la API. Azure usa probes startup/readiness al mismo path.

El SPA sondea al inicio y cada `healthcheckIntervalMinutes` (default 5). Shell: **Backend activo**.

## 6. Swagger

Default apagado. Enciende solo si `SWAGGER_ENABLED=true`.

1. Abra `/swagger`.
2. `POST /api/auth/login` con el usuario sembrado.
3. Authorize: `Bearer {accessToken}` de `data.accessToken`.
4. Cada endpoint de `ApiEndpoints` y `HealthEndpoints` declara summary, description y `Produces` del wrapper.

## 7. Humo funcional (criterios de aceptación)

Con API ready:

1. Login UI o Swagger.
2. `GET /api/ciudades` → 32 ítems; Bogotá una vez (`11001`).
3. Cotización oficial:

   - origen Bogotá, destino Medellín
   - paquete `largoM=0.4`, `anchoM=0.3`, `altoM=0.2`, `pesoKg=4`, `valorDeclarado=80000`
   - esperado: bruto 45000, cargo 450, IVA 8635.50, total **54085.50**

4. Otros oficiales: 8 kg / 600000 → total 62207.25; 15 kg / 1200000 → total 80444.00.
5. `pesoKg=5.1` → bruto 45200 antes de recargo.
6. `valorDeclarado=1500001` → 422. Volumen `> 1.2` → 422.
7. Confirmar venta → 201, `remittanceNumber >= 1000001`.
8. Imprimir guía/factura (`window.print`). Reimpresión: `GET /api/ventas/{id}`.
9. Reporte: paginación y filtro `remesa`.
10. Sin Bearer: 401 en `/api/ciudades`.

Parametrización:

```sql
UPDATE Parametros SET Valor = 0.05 WHERE Clave = 'IvaTasa';
```

Reinicie la API. `GET /api/parametros` debe seguir en `0.05`. El seed no restaura `0.19`.

Bloqueo: 5 logins fallidos en 15 min → 403 `USER_BLOCKED` → `/usuario-bloqueado`.

Query params: abra `/login?demo=1` y compruebe que `demo=1` sobrevive al navegar (`queryParamsHandling: 'preserve'`).

Saga local: tras una venta, stdout muestra `venta-registrada` con `"adapter":"local"`. PDF stub en `saga-data/pdfs/{remesa}.pdf` (Compose: volumen `api-saga-data`). Forzar DLQ: `SAGA_FORCE_FAIL_STAGE=dian`.

## 8. Pruebas y cobertura

Las pruebas de API (`ApiContractTests`, `HealthEndpointTests`) exigen SQL Server en `127.0.0.1,1433`. Si SQL no está, fallan con `SQL Server no está disponible`.

Backend, desde `backend/`:

```powershell
dotnet test FastAndFurious.slnx
dotnet test FastAndFurious.slnx --filter Category=Oficial
```

Cobertura, desde la raíz:

```powershell
powershell -File scripts/check-backend-coverage.ps1
```

Usa `backend/coverlet.runsettings` (Cobertura; excluye `Migrations`). Falla si líneas o ramas `< 90%`.

Frontend:

```powershell
cd frontend
npx ng test --no-watch --coverage
npx ng build
```

`angular.json` umbral 90 % líneas y ramas.

NUnit 5, aserciones `Assert.That`. No hay xUnit ni MSTest.

**No hay** pipeline CI en el repo (ni `.github/workflows` ni `azure-pipelines`). RNF-05 / ADR-012 hablan de CI; hoy la puerta de 90 % es local (script + builder Angular). Compose **no** ejecuta tests.

## 9. Terraform (solo revisión)

```powershell
$env:PATH = "$env:LOCALAPPDATA\fastandfurious-terraform;$env:PATH"
cd C:\FastAndFurious\terraform
terraform init -backend=false
terraform fmt -recursive -check
terraform validate
```

No `apply`. Guía: [`guides/terraform.md`](../guides/terraform.md).

## 10. Qué debe ver un health Azure de referencia

Cuerpo real de `/health` el 27-dic-2026 (extracto): `succeeded: true`, `database: Healthy`, `startup: Migraciones y seed verificados`.
