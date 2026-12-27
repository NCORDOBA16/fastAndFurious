# Guía de despliegue — FastAndFurious

Documento para quien evalúa la prueba técnica. Siga los pasos en orden. El repositorio es **solo local**: no hay remoto, no hay que hacer `push` ni publicar nada.

La ruta rápida es Docker Compose con SQL Server local. El resto cubre ejecución en el host, pruebas, Terraform (solo validación) y el escenario de parametrización.

Índice de guías: [`guides/README.md`](README.md). Persistencia en la Azure SQL **ya creada**: [`azure-sql.md`](azure-sql.md). Esa base tiene acceso de red pública **Disabled**; hasta que exista un camino de red válido, el backend local o Docker no puede usarla. No cree una segunda base Azure SQL como paso por defecto.

## 1. Prerrequisitos

Sistema: **Windows**.

| Herramienta | Obligatorio | Uso |
| --- | --- | --- |
| Docker Desktop | Sí, para la ruta rápida y para SQL Server | Compose: SQL Server + API + SPA |
| .NET SDK 10 | Solo si ejecuta API, tests o cifra la cadena en el host | `backend/global.json` fija **10.0.405** (`rollForward: latestFeature`) |
| Node.js **22.22.3+** y npm 10+ | Solo si ejecuta el SPA o sus tests en el host | Angular 22. En esta máquina el Node portable está en `%LOCALAPPDATA%\fastandfurious-node\node-v22.24.0-win-x64` |
| Terraform **>= 1.14.0 y < 2.0.0** | Solo si revisa IaC | `terraform fmt` y `terraform validate`. **No aplicar.** |

Compruebe versiones:

```powershell
docker version
dotnet --version
node -v
terraform version
```

Los comandos de backend (`dotnet run`, `dotnet test`, `dotnet ef`, herramienta de cifrado) deben ejecutarse **desde `backend/`**, porque `global.json` vive ahí y fija el SDK 10.0.405.

Trabaje siempre desde la raíz del repo:

```powershell
cd C:\FastAndFurious
```

## 2. Qué obtiene al desplegar

| Pieza | Qué es |
| --- | --- |
| SPA Angular | UI en español: login, admisión/cotización, impresión, reporte |
| API .NET 10 | REST con JWT, Response Pattern `{ errors, message, data, succeeded, httpCode }` |
| SQL Server 2022 | Base `FastAndFurious`, Code First (`Database.Migrate()`), seed insert-only |
| Swagger | UI de la API si `SWAGGER_ENABLED=true` |
| Health | Liveness, readiness y reporte agregado |
| Usuario sembrado | `operador` / `Operador.2026!` |
| 32 ciudades | Capitales departamentales |
| Parámetros | Tarifas, rangos, topes e IVA leídos de SQL Server |

Al arrancar, la API espera SQL Server, aplica migraciones, ejecuta el seed **solo inserción** y marca readiness. `GET /health/ready` responde 200 solo después de esa verificación.

## 3. Variables de entorno y secretos

Copie el ejemplo y use esos valores de demo local. **No commitee `.env`.**

```powershell
copy .env.example .env
```

La API **no** lee una cadena SQL en claro y **no** tiene fallback a texto plano ni a `ConnectionStrings__SqlServer`. Al iniciar descifra `CONNECTIONSTRING_CIPHERTEXT` con `CONNECTIONSTRING_AES_KEY` (AES-256-GCM). Si falta cualquiera de las dos, o el payload/clave es inválido, el arranque falla.

Formato real del código (`AesGcmConnectionStringProtector`):

- `CONNECTIONSTRING_AES_KEY`: Base64 de una clave de **32 bytes**.
- `CONNECTIONSTRING_CIPHERTEXT`: Base64 de `nonce (12 bytes) || ciphertext || tag (16 bytes)`.
- Texto plano: UTF-8 de la cadena SQL Server.
- Compose no inyecta el ciphertext del host: copia `CONNECTIONSTRING_CIPHERTEXT_DOCKER` a `CONNECTIONSTRING_CIPHERTEXT` dentro del contenedor API, porque ahí el servidor SQL se llama `sqlserver`.

Cadena en claro de demo **solo para cifrar** (no se inyecta en la API):

```text
Host:     Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False
Compose:  Server=sqlserver,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False
```

En Windows use `127.0.0.1` en la cadena del host: `localhost` puede resolver a IPv6 (`::1`) y el puerto publicado por Compose queda en IPv4.

### 3.1 Archivo `.env` (API, Compose, SQL Server, SPA)

Valores de demo tomados de `.env.example`. Los ciphertext cambian si regenera la clave o la contraseña de `sa`.

| Variable | Obligatoria | Default si falta | Dónde se usa | Ejemplo local de demo | Secreto |
| --- | --- | --- | --- | --- | --- |
| `MSSQL_SA_PASSWORD` | Sí en Compose | Ninguno. Compose falla si falta | Compose → contenedor SQL Server (`sa`) | `FastAndFurious_2026!` | Sí |
| `CONNECTIONSTRING_AES_KEY` | Sí para la API | Ninguno. La API no arranca | API (host y Compose). Terraform inyecta `connectionstring_aes_key` | `aLq7Hd2v9M34lCK1Fn8mPh/zI95KQtFJix595EhFaGw=` | Sí |
| `CONNECTIONSTRING_CIPHERTEXT` | Sí para la API en el host | Ninguno. La API no arranca | API en el host y herramientas EF. Payload de `Server=127.0.0.1,1433;...` | `v4b8U4iq2rcW+X9LpKUYoupA8StcSmd8fIp6XoYK3iHr0za028tcfuoSJV7RaSMtPqkPdIsQdN9/rFF85X7QQz8B7ZIq+ge7ZB9hqu30WtaiJFELenZdCGl92JkYcletYY6uqG4+yn3xs/ciruE3dqUbvlERE+yaGL+PvuWIOE2eYmtYKgJl0f07LT9liOZosySLNE+UkIlSf7fL` | Sí |
| `CONNECTIONSTRING_CIPHERTEXT_DOCKER` | Sí en Compose | Ninguno. Compose falla si falta | Compose lo copia a `CONNECTIONSTRING_CIPHERTEXT` del contenedor API. Payload de `Server=sqlserver,1433;...` | `GI33g9pJOnTU+y0AxmxZrSOE3z+h9DIUrYKmiFsXlOcnBnLxXJYSgqvvubpA9haQKJXdcl2s/ugZ2ALounBV0ravdZSwIUB0KxvAdJx5gCgeSJ7q0yheaoh8HcBCD3uqOOudlh6fM3WUp+hIz7RnA3PYBdB0lyUg/iqhagLAvOmTNGCA2YpNM2loNybLpacgaBNV+XNus5aNHOu7` | Sí |
| `JWT_SECRET` | Sí para la API | Ninguno. La API no arranca | API (HMAC-SHA256) | `local-dev-jwt-secret-key-32chars!!` | Sí |
| `JWT_ISSUER` | Sí para la API | Ninguno | API | `FastAndFurious` | No |
| `JWT_AUDIENCE` | Sí para la API | Ninguno | API | `FastAndFurious.Spa` | No |
| `AUTH_RETRY_MAX_ATTEMPTS` | Sí para la API | Ninguno. Entero positivo | API (Polly en login, logout y refresh) | `3` | No |
| `AUTH_RETRY_BASE_DELAY_MS` | Sí para la API | Ninguno. Entero positivo | API (Polly) | `200` | No |
| `SWAGGER_ENABLED` | Sí en Compose. En el host, si no existe, Swagger queda apagado | API: `false`. Compose exige el valor | API | `true` | No |
| `COOKIE_SECURE` | Recomendada en HTTP local | Si no es exactamente `false`, la cookie de refresh va `Secure` | API | `false` | No |
| `COOKIE_SAMESITE` | Recomendada en HTTP local | `Strict` | API | `Lax` | No |
| `CORS_ORIGINS` | No | `http://localhost:4200,http://127.0.0.1:4200` | API | `http://localhost:4200,http://127.0.0.1:4200` | No |
| `SAGA_DATA_PATH` | No | `saga-data` junto al binario. Compose fija `/app/saga-data` | API (adaptador local de saga) | `saga-data` | No |
| `SAGA_MAX_ATTEMPTS` | No | `3` | API (reintentos de saga local) | `3` | No |
| `SEED_USERNAME` | No | `operador` | API (seed y verificación de arranque) | `operador` | No |
| `SEED_PASSWORD` | No | `Operador.2026!` | API (seed). El verificador exige que el hash coincida | `Operador.2026!` | Sí |
| `HEALTHCHECK_INTERVAL_MINUTES` | No | `5` | SPA en Compose (nginx escribe `config.json`). **No está en `.env.example`**; puede añadirla a `.env` | `5` | No |
| `SAGA_FORCE_FAIL_STAGE` | No | Ausente = sin fallo forzado | API. Valor `dian` fuerza el camino DLQ de demostración | (omitir) | No |

Compose también fija, sin pedirlas en `.env`:

| Variable | Valor en Compose | Dónde |
| --- | --- | --- |
| `ACCEPT_EULA` | `Y` | SQL Server |
| `MSSQL_PID` | `Developer` | SQL Server |
| `ASPNETCORE_ENVIRONMENT` | `Development` | API |
| `ASPNETCORE_URLS` | `http://+:8080` | API |
| `COOKIE_SECURE` | `false` | API (Compose pisa `.env`) |
| `COOKIE_SAMESITE` | `Lax` | API (Compose pisa `.env`) |
| `CONNECTIONSTRING_CIPHERTEXT` | valor de `CONNECTIONSTRING_CIPHERTEXT_DOCKER` | API |

La API en el host carga `.env` subiendo directorios desde el directorio de trabajo o el del binario. `launchSettings.json` del perfil `http` ya trae JWT, reintentos, AES, cookies y `SWAGGER_ENABLED=true` para `dotnet run`. Aun así copie `.env`: Compose y el resto del flujo lo usan.

Si cambia `MSSQL_SA_PASSWORD`, regenere **los dos** ciphertext.

### 3.2 Regenerar clave y ciphertext AES

AES-GCM usa un nonce aleatorio: cada cifrado produce un payload distinto. Cualquier payload generado con la misma clave y la misma cadena en claro es válido.

Desde la raíz, con .NET SDK disponible (`backend/global.json`):

```powershell
powershell -File scripts/encrypt-connection-string.ps1 -GenerateKey
powershell -File scripts/encrypt-connection-string.ps1 -Plaintext "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False" -Key "<CONNECTIONSTRING_AES_KEY>"
powershell -File scripts/encrypt-connection-string.ps1 -Plaintext "Server=sqlserver,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False" -Key "<CONNECTIONSTRING_AES_KEY>"
```

El primer comando imprime `CONNECTIONSTRING_AES_KEY`. El segundo imprime el ciphertext del host. El tercero imprime el valor que debe ir en `CONNECTIONSTRING_CIPHERTEXT_DOCKER`.

Equivalente desde `backend/`:

```powershell
cd backend
dotnet run --project tools/EncryptConnectionString -- --generate-key
dotnet run --project tools/EncryptConnectionString -- --plaintext "Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False" --key "<CONNECTIONSTRING_AES_KEY>"
```

Copie `CONNECTIONSTRING_AES_KEY`, `CONNECTIONSTRING_CIPHERTEXT` (host) y `CONNECTIONSTRING_CIPHERTEXT_DOCKER` (Compose) a `.env`.

### 3.3 SPA: configuración de runtime (no son variables de `.env` del Angular)

| Nombre | Obligatoria | Default si falta | Dónde se usa | Ejemplo | Secreto |
| --- | --- | --- | --- | --- | --- |
| `healthcheckIntervalMinutes` en `config.json` | No | `5` | SPA. En `ng serve` sale de `frontend/public/config.json`. En Compose lo genera nginx desde `HEALTHCHECK_INTERVAL_MINUTES` | `5` | No |
| `authRetryMaxAttempts` | Sí en el build del SPA | Ninguno silencioso. Está compilado en `frontend/src/environments/` | SPA (reintentos de login/logout/refresh) | `3` | No |
| `authRetryBaseDelayMs` | Sí en el build del SPA | Ninguno silencioso. Compilado | SPA | `200` | No |

El evaluador no configura `authRetry*` en `.env`: ya van en el código del SPA, alineados con los valores de demo de la API.

### 3.4 Terraform (solo revisión de IaC; no aplicar)

Archivo de ejemplo: `terraform/terraform.tfvars.example`. Copiarlo a `terraform.tfvars` **solo** si más adelante se autoriza un plan/apply. `terraform.tfvars` no se commitea.

Variables **sin default** (secretos). Hacen falta para `plan`/`apply`. `fmt` y `validate` no las exigen.

| Variable Terraform | Obligatoria para apply | Default | Dónde se usa | Ejemplo de demo (placeholder del example) | Secreto |
| --- | --- | --- | --- | --- | --- |
| `jwt_secret` | Sí | Ninguno. Mínimo 32 caracteres | Se inyecta como `JWT_SECRET` | `replace-with-a-32-character-minimum-secret` | Sí |
| `sql_administrator_password` | Sí | Ninguno. Mínimo 8 caracteres y reglas de Azure | Administrador de Azure SQL | `ReplaceWithStrongP@ss1` | Sí |
| `connectionstring_aes_key` | Sí | Ninguno | Se inyecta como `CONNECTIONSTRING_AES_KEY` | `replace-with-base64-of-32-byte-aes-key` | Sí |
| `connectionstring_ciphertext` | Sí | Ninguno | Se inyecta como `CONNECTIONSTRING_CIPHERTEXT` | `replace-with-aes-256-gcm-base64-payload` | Sí |

También puede pasarlas por entorno, sin archivo:

```powershell
$env:TF_VAR_jwt_secret = "<secreto-de-al-menos-32-caracteres>"
$env:TF_VAR_sql_administrator_password = "<password-azure-sql>"
$env:TF_VAR_connectionstring_aes_key = "<base64-32-bytes>"
$env:TF_VAR_connectionstring_ciphertext = "<payload-aes-gcm>"
```

Variables Terraform **con default** (el example ya trae las no secretas habituales):

| Variable | Default | Secreto | Notas |
| --- | --- | --- | --- |
| `location` | `eastus` | No | Región |
| `environment` | `demo` | No | Solo admite `demo` |
| `project_name` | `faf` | No | 3 a 8 letras minúsculas |
| `use_placeholder_images` | `true` | No | Imagen pública de ejemplo hasta publicar en ACR |
| `swagger_enabled` | `true` | No | Inyecta `SWAGGER_ENABLED` |
| `sql_allowed_client_ips` | `[]` | No | IPs para editar parámetros en Azure SQL |
| `jwt_issuer` | `FastAndFurious` | No | |
| `jwt_audience` | `FastAndFurious.Spa` | No | |
| `auth_retry_max_attempts` | `3` | No | |
| `auth_retry_base_delay_ms` | `200` | No | |
| `seed_username` | `operador` | No | Inyecta `SEED_USERNAME` |
| `seed_password` | `Operador.2026!` | Sí | Inyecta `SEED_PASSWORD` |
| `sql_administrator_login` | `fafadmin` | No | No puede ser `sa` ni `admin` |
| `sql_database_name` | `FastAndFurious` | No | |
| `sql_sku_name` | `S0` | No | |
| `acr_sku` | `Basic` | No | |
| `container_image_tag` | `demo` | No | |
| `log_retention_days` | `30` | No | |
| `tags` | `{}` | No | |

Terraform **no** declara `HEALTHCHECK_INTERVAL_MINUTES` ni `MSSQL_SA_PASSWORD`. El runtime Azure usa Azure SQL, no el `sa` de Docker.

## 4. Ruta rápida: Docker Compose

Requisito: Docker Desktop en ejecución.

### Paso 1. Variables

```powershell
cd C:\FastAndFurious
copy .env.example .env
```

Abra `.env` y confirme que existen, como mínimo:

- `MSSQL_SA_PASSWORD`
- `CONNECTIONSTRING_AES_KEY`
- `CONNECTIONSTRING_CIPHERTEXT`
- `CONNECTIONSTRING_CIPHERTEXT_DOCKER`
- `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`
- `AUTH_RETRY_MAX_ATTEMPTS`, `AUTH_RETRY_BASE_DELAY_MS`
- `SWAGGER_ENABLED=true`

Los valores de `.env.example` ya descifran a las cadenas de demo (`127.0.0.1` en el host, `sqlserver` en Compose). No hace falta cifrar de nuevo si no cambió `MSSQL_SA_PASSWORD` ni la clave AES. Si cambia la contraseña de `sa`, regenere **los dos** ciphertext (sección 3.2).

Opcional: añada `HEALTHCHECK_INTERVAL_MINUTES=5` si quiere dejar explícito el intervalo del SPA.

### Paso 2. Construir y levantar

```powershell
docker compose -f docker-compose.yml up --build
```

En segundo plano:

```powershell
docker compose -f docker-compose.yml up --build -d
```

Orden de arranque: SQL Server healthy → API healthy (`/health/ready`) → SPA.

### Paso 3. Esperar a healthy

```powershell
docker compose -f docker-compose.yml ps
```

Espere a que `fastandfurious-sqlserver`, `fastandfurious-api` y `fastandfurious-spa` estén `healthy`. SQL Server puede tardar más de 30 s en el primer arranque. La API reintenta la conexión hasta unos 60 s y luego migra y siembra.

Compruebe readiness:

```powershell
Invoke-WebRequest -Uri http://localhost:5080/health/ready -UseBasicParsing
```

Debe devolver HTTP 200 y `"status":"ready"` (o equivalente dentro de `data`).

### Paso 4. URLs exactas

| Recurso | URL |
| --- | --- |
| Frontend | http://localhost:4200 |
| Backend | http://localhost:5080 |
| Swagger | http://localhost:5080/swagger |
| Liveness | http://localhost:5080/health/live |
| Readiness | http://localhost:5080/health/ready |
| Salud agregada | http://localhost:5080/health |

En Compose, nginx del SPA también reenvía `/api`, `/health` y `/swagger` desde el origen `http://localhost:4200`. Swagger de la API sigue en el puerto 5080.

Los puertos de Compose se publican en `127.0.0.1` (4200, 5080, 1433).

### Paso 5. Credenciales sembradas

| Campo | Valor |
| --- | --- |
| Usuario | `operador` |
| Contraseña | `Operador.2026!` |

Si el usuario ya existe, el seed **no** actualiza la contraseña.

## 5. Lista de humo

Haga esto con Compose en healthy, o con API + SPA en el host.

1. **Ready.** `GET http://localhost:5080/health/ready` → 200. `GET /health/live` → 200. `GET /health` → 200 e incluye la base de datos.
2. **Login.** Abra http://localhost:4200 , entre con `operador` / `Operador.2026!`.
3. **Backend activo.** En la barra superior debe verse el indicador **Backend activo**.
4. **32 ciudades.** En Admisión, los desplegables de ciudad origen y destino deben listar las 32 capitales (por ejemplo Bogotá y Medellín).
5. **Cotización oficial.** Complete remitente y destinatario con datos válidos, por ejemplo:
   - Tipo `CC`, documento `1234567890`, nombre `Ana`, apellido `Perez`, dirección `Calle 1 # 2-3`, teléfono `3001234567`
   - Destinatario análogo
   - Origen Bogotá, destino Medellín
   - Largo `0.4`, ancho `0.3`, alto `0.2`, peso `4`, valor declarado `80000`
   - La liquidación debe mostrar **Total 54.085,50** (bruto 45.000, cargo 450, IVA 8.635,50 con IVA 19 %).
6. **Venta.** Pulse **Confirmar venta**. Debe aparecer un número de remesa `>= 1000001`.
7. **Impresión.** Use **Imprimir remesa** o **Generar factura**, y el botón **Imprimir** del documento (`window.print`).
8. **Reporte.** Vaya a **Reporte**, filtre por el número de remesa y compruebe la fila, **Imprimir Guía** e **Imprimir Factura**.

Swagger: http://localhost:5080/swagger . Autorice con `Bearer {accessToken}` obtenido en `POST /api/auth/login`.

## 6. Escenario del enunciado: cambiar IVA o tarifa en SQL Server

El seed es **solo inserción**. Si la clave del parámetro ya existe, un reinicio **no** restaura el valor por defecto.

Valores sembrados por defecto:

| Clave | Valor inicial |
| --- | --- |
| `TarifaBase` | `45000` |
| `PesoBaseKg` | `5` |
| `ValorKgAdicional` | `2000` |
| `TopeValorDeclarado` | `1500000` |
| `TopeVolumenM3` | `1.2` |
| `IvaTasa` | `0.19` |

### 6.1 Cambiar IVA

Con SQL Server de Compose en marcha:

```powershell
docker exec -it fastandfurious-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "FastAndFurious_2026!" -C -d FastAndFurious -Q "UPDATE Parametros SET Valor = 0.05 WHERE Clave = 'IvaTasa'; SELECT Clave, Valor FROM Parametros WHERE Clave IN ('IvaTasa','TarifaBase');"
```

Si cambió `MSSQL_SA_PASSWORD`, use esa contraseña.

### 6.2 Reiniciar la API

Compose:

```powershell
docker compose -f docker-compose.yml restart api
```

Espere a que `fastandfurious-api` vuelva a `healthy`.

Host: detenga `dotnet run` y vuelva a lanzarlo desde `backend/`.

### 6.3 Confirmar que el seed no restauró el default

- `GET /health/ready` → 200.
- Login y `GET /api/parametros` (Swagger o la UI): `IvaTasa` debe seguir en `0.05`, no en `0.19`.
- Cotice de nuevo el paquete de 4 kg y valor declarado 80.000. El IVA y el total deben usar **0.05**, no 54.085,50.

Opcional, el mismo flujo con tarifa:

```sql
UPDATE Parametros SET Valor = 50000 WHERE Clave = 'TarifaBase';
```

Tras reiniciar, un envío de 4 kg debe cotizar bruto 50.000, no 45.000.

### 6.4 Restaurar defaults

```powershell
docker exec -it fastandfurious-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "FastAndFurious_2026!" -C -d FastAndFurious -Q "UPDATE Parametros SET Valor = 0.19 WHERE Clave = 'IvaTasa'; UPDATE Parametros SET Valor = 45000 WHERE Clave = 'TarifaBase';"
docker compose -f docker-compose.yml restart api
```

Vuelva a cotizar 4 kg / 80.000: el total debe ser otra vez **54.085,50**.

## 7. Ruta local sin Docker para API y Angular

SQL Server sigue haciendo falta. Lo más simple es levantarlo con Compose y ejecutar API y SPA en el host.

### 7.1 SQL Server

```powershell
cd C:\FastAndFurious
copy .env.example .env
docker compose -f docker-compose.yml up -d sqlserver
docker compose -f docker-compose.yml ps
```

Espere a que `fastandfurious-sqlserver` esté `healthy`. Puerto publicado: `127.0.0.1:1433`.

Cadena en claro (la API no la lee; solo sirve para cifrar o para un cliente SQL):

```text
Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=FastAndFurious_2026!;TrustServerCertificate=True;Encrypt=False
```

La API del host usa `CONNECTIONSTRING_CIPHERTEXT` (no el de Docker).

### 7.2 API en el host

Los comandos de backend van **desde `backend/`**:

```powershell
cd C:\FastAndFurious\backend
$env:ASPNETCORE_ENVIRONMENT = "Development"
dotnet run --project src/FastAndFurious.Api
```

La API escucha en http://localhost:5080 . Swagger: deje `SWAGGER_ENABLED=true`.

Migraciones a mano (opcionales; el arranque ya ejecuta `Database.Migrate()`):

```powershell
cd C:\FastAndFurious\backend
dotnet tool restore
dotnet ef database update --project src/FastAndFurious.Infrastructure --startup-project src/FastAndFurious.Api
```

Las herramientas EF también descifran `CONNECTIONSTRING_CIPHERTEXT`. El `.env` de la raíz debe estar presente.

### 7.3 Angular en el host

```powershell
$env:PATH = "$env:LOCALAPPDATA\fastandfurious-node\node-v22.24.0-win-x64;$env:PATH"
node -v
cd C:\FastAndFurious\frontend
npm install
npx ng serve
```

Abra http://localhost:4200 . `ng serve` reenvía `/api` y `/health` a `http://localhost:5080`. Swagger se abre en el puerto 5080.

Puede abrir `http://localhost:4200/login?demo=1` y comprobar que el query param se conserva al navegar.

En esta ruta el intervalo de salud sale de `frontend/public/config.json` (`healthcheckIntervalMinutes`: 5), no de `HEALTHCHECK_INTERVAL_MINUTES`.

No levante a la vez el SPA de Compose y `ng serve`: ambos usan el puerto 4200. Tampoco la API de Compose y `dotnet run` a la vez: ambos usan 5080.

## 8. Pruebas y cobertura

Las pruebas de API necesitan SQL Server alcanzable en `127.0.0.1,1433` con la contraseña de demo `FastAndFurious_2026!`. Deje `sqlserver` de Compose healthy antes de `dotnet test`.

### Backend (NUnit)

Desde `backend/`:

```powershell
cd C:\FastAndFurious\backend
dotnet test FastAndFurious.slnx
```

Casos oficiales: deben pasar al 100 %.

```powershell
dotnet test FastAndFurious.slnx --filter Category=Oficial
```

Cobertura (umbral 90 % líneas y ramas), desde la raíz:

```powershell
cd C:\FastAndFurious
powershell -File scripts/check-backend-coverage.ps1
```

### Frontend

```powershell
cd C:\FastAndFurious\frontend
npx ng test --no-watch --coverage
npx ng build
```

El builder falla si líneas o ramas bajan de 90 %.

## 9. Intervalo de monitoreo de salud

El SPA comprueba el backend al iniciar y luego cada **`HEALTHCHECK_INTERVAL_MINUTES`** minutos. Default: **5** si la variable o el archivo no existen, o si el valor no es un entero positivo.

| Modo | Origen del intervalo |
| --- | --- |
| Compose | Variable del servicio `spa`. Default Compose: `5`. nginx escribe `/config.json` al arrancar el contenedor |
| `ng serve` | `frontend/public/config.json` → `"healthcheckIntervalMinutes": 5` |

Con backend y base sanos, el shell muestra **Backend activo**. Si la API o SQL Server no responden, una pantalla en español indica el estado de cada uno.

## 10. Azure SQL existente y Terraform

**Errata de revisión (27-dic-2026):** el párrafo de red más abajo quedó desactualizado. La CLI de esa fecha mostró acceso público **Enabled**, regla `AllowAllWindowsAzureIps` y una IP de cliente. Terraform **reutiliza** esta SQL (data sources); no crea otra. El inventario vigente está en [`docs/inventario-recursos.md`](../docs/inventario-recursos.md). No cambie firewall desde esta guía.

Hay una Azure SQL ya creada. Reutilizarla: [`azure-sql.md`](azure-sql.md).

| Dato | Valor |
| --- | --- |
| Cuenta Azure CLI de este trabajo | `richard.narvaez1231@hotmail.com` |
| Resource group | `rg-sql-dev-eastus` |
| Servidor / FQDN | `sql-fastandfurious-dev` / `sql-fastandfurious-dev.database.windows.net` |
| Base | `FastAndFurious` (Online, Basic) |
| Usuario SQL | `adminDB` (la contraseña la aporta el operador al cifrar; no se commitea) |
| Ubicación reportada / TLS | `centralus` / TLS 1.2 |
| Red | Acceso público **Disabled**. Sin firewall, reglas VNet ni private endpoints en la inspección |

Ese estado de red **bloquea** al backend local o Docker hasta que exista un camino de red válido. Esta guía no cambia el firewall de Azure.

La cadena sigue cifrada con AES-256-GCM (`CONNECTIONSTRING_CIPHERTEXT` + `CONNECTIONSTRING_AES_KEY`). En Compose el contenedor API usa `CONNECTIONSTRING_CIPHERTEXT_DOCKER`.

Terraform de este repo **no** apunta a esa base. Un apply crearía **otro** SQL en `rg-faf-demo` (u otro nombre según `project_name`). Esta fase **no aplica** Terraform a ninguna suscripción. Versión exigida: **`>= 1.14.0, < 2.0.0`**.

```powershell
cd C:\FastAndFurious\terraform
terraform init -backend=false
terraform fmt -recursive
terraform validate
```

No ejecute `terraform apply`. No hace falta `az login` para `fmt`/`validate`.

Detalle: [`terraform.md`](terraform.md) y [`terraform/README.md`](../terraform/README.md).

## 11. Problemas frecuentes

**Docker no está en ejecución.**  
`docker version` falla o Compose no conecta al motor. Arranque Docker Desktop y espere a que el motor esté listo.

**Puerto en uso (4200, 5080 o 1433).**  
Cierre `ng serve`, `dotnet run` u otro SQL Server local. Compose publica en `127.0.0.1`. Compruebe:

```powershell
netstat -ano | findstr ":4200 :5080 :1433"
```

**SQL Server aún no está listo.**  
La API reintenta y `/health/ready` responde 503 hasta migrar y verificar el seed. Espere el healthcheck de `sqlserver` y luego el de `api`. Logs:

```powershell
docker compose -f docker-compose.yml logs sqlserver api
```

**La API no arranca por la cadena o la clave AES.**  
Faltan `CONNECTIONSTRING_CIPHERTEXT` / `CONNECTIONSTRING_AES_KEY`, la clave no es Base64 de 32 bytes, o el ciphertext no corresponde a esa clave. En Compose el contenedor API debe recibir el payload de **Docker** (`CONNECTIONSTRING_CIPHERTEXT_DOCKER`). Si cambió la contraseña de `sa`, regenere ambos ciphertext.

**Swagger no aparece.**  
`SWAGGER_ENABLED` debe ser exactamente `true` (sin distinguir mayúsculas). Si la variable no existe, Swagger queda apagado. En Compose la variable es obligatoria.

**Cookie de refresh / login que no persiste.**  
En HTTP local: `COOKIE_SECURE=false` y `COOKIE_SAMESITE=Lax`. Si `COOKIE_SECURE` falta, la cookie se marca `Secure` y el navegador no la envía por HTTP.

**`localhost` frente a `127.0.0.1`.**  
SQL Server de Compose está publicado en `127.0.0.1:1433`. En la cadena del host use `127.0.0.1`, no `localhost`, para evitar IPv6 `::1`. Las URLs de la guía usan `localhost` para HTTP; si un cliente falla, pruebe `http://127.0.0.1:4200` y `http://127.0.0.1:5080`. CORS de demo incluye ambos orígenes del SPA.

**Versión de Node.**  
Angular 22 pide Node 22.22.3+. `node -v` debe mostrar esa versión o superior. Si el Node del sistema es anterior, anteponga el portable del README al `PATH`.

**SDK de .NET incorrecto.**  
Ejecute `dotnet` desde `backend/`. Fuera de esa carpeta no aplica `global.json` (10.0.405).

**El seed no cambia la contraseña ni el IVA.**  
Es el comportamiento esperado: seed insert-only. Restaure valores con `UPDATE` en SQL Server.

## 12. Qué no hacer

- No ejecute `terraform apply` salvo autorización explícita para una suscripción Azure.
- No cree un segundo servidor o una segunda base Azure SQL como camino por defecto: reutilice `FastAndFurious` en `sql-fastandfurious-dev` ([`azure-sql.md`](azure-sql.md)).
- No cambie el firewall ni el acceso público de esa Azure SQL desde el flujo de evaluación documentado aquí.
- No haga `push`, no agregue remotos y no publique el repositorio: es local.
- No commitee `.env`, `terraform.tfvars`, la contraseña de `adminDB` ni secretos reales.
- No inyecte la cadena SQL en claro en la API: el proceso solo acepta ciphertext + clave AES.
- No use `EnsureCreated()`: el esquema sale de migraciones EF Core.

## 13. Detener el entorno

```powershell
cd C:\FastAndFurious
docker compose -f docker-compose.yml down
```

Los volúmenes `sqlserver-data`, `api-saga-data` y `api-auth-logs` se conservan. Un `down -v` borra la base y el seed se vuelve a insertar en el siguiente arranque.
