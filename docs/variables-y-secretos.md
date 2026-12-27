# Catálogo de variables y secretos

Valores de ejemplo: **solo placeholders**. No copie secretos reales, ciphertext, claves AES, JWT de firma ni la contraseña de Azure SQL a este documento, tickets o capturas.

La API **nunca** lee una cadena SQL en claro. Descifra AES-256-GCM al arrancar (`AesGcmConnectionStringProtector`). No hay fallback a `ConnectionStrings__SqlServer`.

Formato:

- `CONNECTIONSTRING_AES_KEY`: Base64 de exactamente 32 bytes.
- `CONNECTIONSTRING_CIPHERTEXT`: Base64 de `nonce (12) || ciphertext || tag (16)`.
- Texto plano: UTF-8 de la cadena SQL Server.

Regenerar: `powershell -File scripts/encrypt-connection-string.ps1`.

Leyenda de entornos:

- **Host:** `dotnet run` / `ng serve`. La API carga `.env` subiendo directorios (`Program.LoadDotEnvIfPresent`).
- **Compose:** `docker-compose.yml` + `.env`.
- **Azure:** Container Apps en `rg-faf-demo`. Nombres de variables verificados el 27-dic-2026. Valores secretos no se listan.

## 1. Obligatorias de la API (sin default silencioso)

Si faltan, el proceso no arranca (`RequiredEnvironment`).

| Variable | Propósito | Host | Compose | Azure | Placeholder |
| --- | --- | --- | --- | --- | --- |
| `JWT_SECRET` | Clave HMAC-SHA256 del access token. | Obligatoria | Obligatoria (`${JWT_SECRET:?}`) | Secreto `jwt-secret` de la Container App | `<jwt-hmac-secret-min-32-chars>` |
| `JWT_ISSUER` | Issuer validado. Valor cerrado: `FastAndFurious`. | Obligatoria | Obligatoria | Env `JWT_ISSUER=FastAndFurious` (verificado) | `FastAndFurious` |
| `JWT_AUDIENCE` | Audience validada. Valor cerrado: `FastAndFurious.Spa`. | Obligatoria | Obligatoria | Env verificado | `FastAndFurious.Spa` |
| `AUTH_RETRY_MAX_ATTEMPTS` | Tope Polly en login, logout y refresh. Entero `> 0`. Demo: `3`. | Obligatoria | Obligatoria | Env verificado `3` | `3` |
| `AUTH_RETRY_BASE_DELAY_MS` | Delay base Polly (ms). Entero `> 0`. Demo: `200`. | Obligatoria | Obligatoria | Env verificado `200` | `200` |
| `CONNECTIONSTRING_AES_KEY` | Clave AES-256-GCM. | Obligatoria | Obligatoria | Secreto `sql-connection-aes-key` | `<base64-of-32-byte-key>` |
| `CONNECTIONSTRING_CIPHERTEXT` | Payload de la cadena SQL. | Obligatoria (host SQL o Azure SQL) | Compose **no** usa el ciphertext del host: inyecta `CONNECTIONSTRING_CIPHERTEXT_DOCKER` | Secreto `sql-connection-ciphertext` | `<aes-256-gcm-base64-payload>` |

`JWT_SECRET` no tiene validación de longitud en la API. Terraform sí exige `jwt_secret` de al menos 32 caracteres.

## 2. Cadena SQL, SQL local y cifrado

| Variable | Propósito | Host | Compose | Azure | Placeholder |
| --- | --- | --- | --- | --- | --- |
| `CONNECTIONSTRING_CIPHERTEXT_DOCKER` | Ciphertext cuyo plano apunta a `Server=sqlserver,1433` (Compose) o al FQDN de Azure SQL si se usa `--no-deps`. | No la usa la API del host | Obligatoria; se copia a `CONNECTIONSTRING_CIPHERTEXT` del contenedor API | No aplica | `<aes-256-gcm-base64-payload-docker-or-azure>` |
| `MSSQL_SA_PASSWORD` | Password de `sa` del SQL Server de Compose. | Solo si usa el contenedor `sqlserver` | Obligatoria (`${MSSQL_SA_PASSWORD:?}`) | No aplica | `<local-sa-password>` |
| `ACCEPT_EULA` | Aceptación de licencia de la imagen SQL. | — | Fija `Y` | — | `Y` |
| `MSSQL_PID` | Edición Developer. | — | Fija `Developer` | — | `Developer` |

Cadenas en claro **solo para cifrar** (no se inyectan en la API):

```text
Host local:    Server=127.0.0.1,1433;Database=FastAndFurious;User Id=sa;Password=<local-sa-password>;TrustServerCertificate=True;Encrypt=False
Compose:       Server=sqlserver,1433;Database=FastAndFurious;User Id=sa;Password=<local-sa-password>;TrustServerCertificate=True;Encrypt=False
Azure SQL:     Server=tcp:sql-fastandfurious-dev.database.windows.net,1433;Initial Catalog=FastAndFurious;Persist Security Info=False;User ID=adminDB;Password=<password-adminDB>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

En Windows use `127.0.0.1`, no `localhost`, porque Compose publica 1433 en IPv4.

## 3. Cookies, CORS, Swagger, seed, saga local

| Variable | Propósito | Default si falta | Host local | Compose | Azure (verificado) | Placeholder / valor no secreto |
| --- | --- | --- | --- | --- | --- | --- |
| `SWAGGER_ENABLED` | Enciende Swagger solo si es `true` (ignore case). | `false` | Recomendada `true` | Obligatoria en Compose | `true` | `true` |
| `COOKIE_SECURE` | Si **no** es exactamente `false`, la cookie va `Secure`. `SameSite=None` fuerza `Secure`. | Cookie `Secure` | `false` (HTTP) | Compose **pisa** a `false` | `true` | `false` / `true` |
| `COOKIE_SAMESITE` | `None`, `Lax` o cualquier otro → `Strict`. | `Strict` | `Lax` | Compose **pisa** a `Lax` | `None` | `Lax` / `None` |
| `CORS_ORIGINS` | Orígenes separados por coma. `AllowCredentials`. | `http://localhost:4200,http://127.0.0.1:4200` | Ese default | Default Compose igual | `https://ca-faf-demo-spa.icypond-15519cda.eastus.azurecontainerapps.io` | ver default |
| `SEED_USERNAME` | Usuario sembrado. | `operador` | Opcional | No está en el bloque `environment` de Compose; entra por `env_file: .env` | `operador` | `operador` |
| `SEED_PASSWORD` | Password del seed y de `StartupVerifier`. | `Operador.2026!` | Opcional | Igual, vía `.env` | Secreto `seed-password` | `<seed-password>` |
| `SAGA_DATA_PATH` | Directorio del almacén de saga local (PDF, DLQ). | `saga-data` junto al proceso | Opcional | `/app/saga-data` | No inyectada; el proceso usa el default del contenedor | `saga-data` |
| `SAGA_MAX_ATTEMPTS` | Reintentos por etapa de la saga **local**. | `3` | Opcional | Default `3` | No inyectada | `3` |
| `SAGA_FORCE_FAIL_STAGE` | Si vale `dian`, fuerza el camino DLQ local. | Ausente | Opcional | No declarada | No | omitir o `dian` |
| `ASPNETCORE_ENVIRONMENT` | Entorno ASP.NET. | — | `Development` | `Development` | `Production` | — |
| `ASPNETCORE_URLS` | URL de escucha. | launchSettings `:5080` | `:5080` | `http://+:8080` | `http://+:8080` | — |

Cookie de refresh: nombre `refreshToken`, `HttpOnly`, `Path=/`. Access token: solo JSON `data.accessToken`; el SPA lo guarda en memoria.

## 4. SPA

| Nombre | Propósito | Host `ng serve` | Compose | Azure (verificado) |
| --- | --- | --- | --- | --- |
| `HEALTHCHECK_INTERVAL_MINUTES` | Minutos entre sondeos de salud. Entero `> 0`; si no, default **5**. | No aplica: `frontend/public/config.json` → `healthcheckIntervalMinutes: 5` | Servicio `spa`, default Compose `5`. nginx escribe `config.json`. | **No inyectada.** El script usa default 5. `config.json` Azure mostró `"healthcheckIntervalMinutes": 5`. |
| `API_BASE_URL` | Origen absoluto de la API. Vacío = mismo origen (`apiUrl` relativo / proxy). | Vacío; `proxy.conf.json` reenvía `/api` y `/health` a `:5080` | Vacío; nginx reenvía `/api`, `/health`, `/swagger` a `http://api:8080` | `https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io` (verificado en `config.json`) |
| `authRetryMaxAttempts` / `authRetryBaseDelayMs` | Reintentos del SPA en login/logout/refresh. | Compilados en `frontend/src/environments/` (`3` y `200`). **No** son variables de entorno. | Igual, dentro de la imagen | Igual |

`P-33c` pide topes Polly del **backend** por env obligatorias. El SPA no lee `AUTH_RETRY_*` del entorno: van en el build.

## 5. Variables inyectadas en Azure que el código actual no lee

Terraform y la Container App de la API definen estas variables. Búsqueda en `backend/src`: **cero lecturas**. El runtime sigue el adaptador local.

| Variable Azure | Propósito declarado en Terraform | ¿La lee el código? |
| --- | --- | --- |
| `SERVICEBUS_CONNECTION_STRING` | Bus de la saga | No |
| `AZURE_STORAGE_CONNECTION_STRING` | Blob de logs y PDF | No |
| `AUTH_LOGS_CONTAINER` | Contenedor `auth-logs` | No |
| `PDF_CONTAINER` | Contenedor `pdfs` | No |
| `APPLICATIONINSIGHTS_CONNECTION_STRING` | Telemetría | No hay paquete Application Insights en los `.csproj` |

Los workers (`ca-faf-demo-pdf`, `dian`, `notificacion`, `auditoria`) reciben `SERVICEBUS_CONNECTION_STRING`, `SERVICEBUS_TOPIC`, `SERVICEBUS_SUBSCRIPTION`, Storage e Insights. Las imágenes existen en ACR (`worker-*:demo`). **Este repositorio no contiene el código ni el Dockerfile de esos workers.**

## 6. Terraform

Archivo de ejemplo: `terraform/terraform.tfvars.example`. `terraform.tfvars` no se commitea. Esta revisión **no** aplica Terraform.

### 6.1 Sin default (secretos de apply/plan)

| Variable | Propósito | Placeholder del example |
| --- | --- | --- |
| `jwt_secret` | → `JWT_SECRET`. Mínimo 32 caracteres. | `replace-with-a-32-character-minimum-secret` |
| `sql_administrator_password` | Password de `adminDB`. Solo arma el output sensible `sql_connection_string`. Terraform no crea ni rota el servidor. | `ReplaceWithStrongP@ss1` |
| `connectionstring_aes_key` | → `CONNECTIONSTRING_AES_KEY` | `replace-with-base64-of-32-byte-aes-key` |
| `connectionstring_ciphertext` | → `CONNECTIONSTRING_CIPHERTEXT` | `replace-with-aes-256-gcm-base64-payload` |

También: `TF_VAR_jwt_secret`, `TF_VAR_sql_administrator_password`, `TF_VAR_connectionstring_aes_key`, `TF_VAR_connectionstring_ciphertext`.

### 6.2 Con default

| Variable | Default | Notas |
| --- | --- | --- |
| `location` | `eastus` | Recursos nuevos. La SQL reutilizada está en `centralus`. |
| `environment` | `demo` | Solo admite `demo`. |
| `project_name` | `faf` | 3–8 letras minúsculas. Prefijo `faf-demo`. |
| `use_placeholder_images` | `true` | En el despliegue verificado las apps corren imágenes ACR (`api:demo`, `spa:demo`, workers). El state local no se releyó para el valor actual de esta variable; las imágenes vivas **no** son el placeholder `containerapps-helloworld`. |
| `swagger_enabled` | `true` | → `SWAGGER_ENABLED` |
| `jwt_issuer` | `FastAndFurious` | |
| `jwt_audience` | `FastAndFurious.Spa` | |
| `auth_retry_max_attempts` | `3` | |
| `auth_retry_base_delay_ms` | `200` | |
| `seed_username` | `operador` | |
| `seed_password` | `Operador.2026!` | Sensible. Default de demo. |
| `existing_sql_resource_group_name` | `rg-sql-dev-eastus` | Data source |
| `existing_sql_server_name` | `sql-fastandfurious-dev` | Data source |
| `sql_administrator_login` | `adminDB` | Solo output de cadena |
| `sql_database_name` | `FastAndFurious` | Data source |
| `sql_allowed_client_ips` | `[]` | Conservada; el módulo **no** crea firewall |
| `sql_sku_name` | `S0` | Conservada; **no** cambia el SKU Basic existente |
| `acr_sku` | `Basic` | |
| `container_image_tag` | `demo` | |
| `log_retention_days` | `30` | Log Analytics |
| `tags` | `{}` | Se fusionan con Environment, ManagedBy, Project |

Terraform **no** declara `HEALTHCHECK_INTERVAL_MINUTES` ni `MSSQL_SA_PASSWORD`.

Outputs no sensibles verificados en `terraform.tfstate` local (serial 35): `acr_login_server`, `api_fqdn`, `spa_fqdn`, `resource_group_name`, `sql_server_fqdn`, `sql_database_name`, `servicebus_namespace_name`, `storage_account_name`, `application_insights_name`, `worker_names`. `sql_connection_string` es sensible: no consultarlo en una revisión salvo necesidad operativa.

## 7. Dónde viven los valores de demo locales

| Archivo | Contenido | Riesgo |
| --- | --- | --- |
| `.env.example` | Valores de demo local, incluido material AES y JWT de desarrollo | Está en el repo a propósito para el evaluador. Trátelo como secreto de demo, no de producción. |
| `backend/src/FastAndFurious.Api/Properties/launchSettings.json` | JWT, AES y ciphertext de demo para `dotnet run` | Igual. |
| `.env` | Copia local | Gitignored |
| `terraform.tfvars` / `terraform.tfstate` | Secretos de apply | Gitignored. El state local existe en esta máquina. |

Este catálogo no replica esos valores.

## 8. Matriz rápida local vs Docker vs Azure

| Tema | Host | Compose | Azure |
| --- | --- | --- | --- |
| SQL | Contenedor `sqlserver` en `127.0.0.1,1433` o Azure SQL | Host `sqlserver` | `sql-fastandfurious-dev.database.windows.net` |
| Ciphertext | `CONNECTIONSTRING_CIPHERTEXT` | `CONNECTIONSTRING_CIPHERTEXT_DOCKER` → `CONNECTIONSTRING_CIPHERTEXT` | Secreto de Container App |
| Cookie | `Secure=false`, `SameSite=Lax` | Igual, forzado por Compose | `Secure=true`, `SameSite=None` |
| Origen SPA→API | Proxy `ng serve` | nginx mismo origen `:4200` | FQDN distintos; SPA usa `API_BASE_URL` |
| Swagger | `SWAGGER_ENABLED` | Obligatorio en `.env` | `true` |
| Health SPA | `config.json` estático | nginx genera `config.json` | nginx genera `config.json` con `API_BASE_URL` |
| Saga / logs | Disco local | Volúmenes `api-saga-data`, `api-auth-logs` | Infra Azure existe; código API sigue disco del contenedor |
