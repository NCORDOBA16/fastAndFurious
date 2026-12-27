# Azure SQL existente — FastAndFurious

Guía operativa para reutilizar la base **ya creada**. No cree un segundo servidor ni una segunda base. El root module de Terraform lee esta base con data sources y no la duplica. No cambie el firewall, el acceso público ni las reglas de red de Azure desde esta guía.

El arranque local con SQL Server de Compose sigue en [`despliegue.md`](despliegue.md). El IaC de demo está en [`terraform.md`](terraform.md).

## 1. Inventario documentado

Cuenta de Azure CLI usada en este trabajo: `richard.narvaez1231@hotmail.com`.

| Recurso | Valor |
| --- | --- |
| Resource group | `rg-sql-dev-eastus` |
| Servidor SQL | `sql-fastandfurious-dev` |
| FQDN | `sql-fastandfurious-dev.database.windows.net` |
| Base | `FastAndFurious` |
| Estado / SKU | Online, Basic |
| Usuario SQL | `adminDB` |
| Ubicación reportada del servidor | `centralus` |
| TLS | 1.2 |
| Acceso de red pública | **Enabled** (inspección de esta sesión; no lo cambió Terraform) |
| Firewall | `AllowAllWindowsAzureIps` (`0.0.0.0`) y una regla de IP de cliente |
| Reglas VNet | Ninguna |
| Private endpoints | Ninguno |

La contraseña de `adminDB` **no** está en el repositorio. El revisor u operador la suministra en el momento de cifrar la cadena y **nunca** la commitea, ni la pega en tickets, chats o capturas.

Comprobación de solo lectura (no modifica Azure):

```powershell
az login
az account show
az sql server show --name sql-fastandfurious-dev --resource-group rg-sql-dev-eastus --query "{name:name,fqdn:fullyQualifiedDomainName,location:location,publicNetworkAccess:publicNetworkAccess,minimalTlsVersion:minimalTlsVersion}"
az sql db show --name FastAndFurious --server sql-fastandfurious-dev --resource-group rg-sql-dev-eastus --query "{name:name,status:status,sku:currentSku.name}"
az sql server firewall-rule list --server sql-fastandfurious-dev --resource-group rg-sql-dev-eastus
```

Confirme que `az account show` corresponde a la cuenta de este trabajo antes de leer recursos.

## 2. Conectividad

En esta sesión el servidor tiene **acceso de red pública habilitado**. Hay regla `AllowAllWindowsAzureIps` y una regla de IP de cliente. No hay reglas VNet ni private endpoints.

Eso abre un camino de red público sujeto al firewall. No implica que la API local, Docker o Container Apps ya autentiquen: hace falta la contraseña de `adminDB` y una cadena cifrada. Esta guía **no** modifica acceso público, firewall ni private endpoints.

El módulo Terraform reutiliza este servidor. No crea otro SQL ni otras reglas de firewall. Container Apps podrían alcanzar el FQDN público si Azure las trata como servicio de Azure y la regla `AllowAllWindowsAzureIps` sigue presente; la autenticación sigue dependiendo de `adminDB`.

## 3. Cadena de conexión (solo para cifrar)

La API **no** lee texto plano y **no** tiene fallback a `ConnectionStrings__SqlServer`. Al iniciar descifra AES-256-GCM.

Formato del payload:

- `CONNECTIONSTRING_AES_KEY`: Base64 de exactamente 32 bytes.
- `CONNECTIONSTRING_CIPHERTEXT`: Base64 de `nonce (12 bytes) || ciphertext || tag (16 bytes)`.
- Texto plano: UTF-8 de la cadena SQL Server.

Cadena de la base existente. Sustituya `<password-adminDB>` por la contraseña que suministra el operador. No la guarde en el repo.

```text
Server=tcp:sql-fastandfurious-dev.database.windows.net,1433;Initial Catalog=FastAndFurious;Persist Security Info=False;User ID=adminDB;Password=<password-adminDB>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

Azure SQL exige `Encrypt=True`. El host y el contenedor usan el **mismo** FQDN: no hay alias `sqlserver` ni `127.0.0.1` en este camino.

## 4. Cifrar y cargar variables

Requisito: .NET SDK 10. Ejecute `dotnet` desde `backend/` cuando use la herramienta; el script de la raíz ya entra a `backend/`.

Desde `C:\FastAndFurious`:

```powershell
powershell -File scripts/encrypt-connection-string.ps1 -GenerateKey
```

Guarde la clave Base64 en un sitio local. No la commitee. Luego cifre (la contraseña solo vive en su sesión):

```powershell
powershell -File scripts/encrypt-connection-string.ps1 -Plaintext "Server=tcp:sql-fastandfurious-dev.database.windows.net,1433;Initial Catalog=FastAndFurious;Persist Security Info=False;User ID=adminDB;Password=<password-adminDB>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" -Key "<CONNECTIONSTRING_AES_KEY>"
```

AES-GCM usa nonce aleatorio: cada ejecución produce un ciphertext distinto. Cualquier payload generado con esa clave y esa cadena es válido.

Copie a `.env` (archivo local, ignorado por Git):

| Variable | Valor en este camino |
| --- | --- |
| `CONNECTIONSTRING_AES_KEY` | Clave Base64 de 32 bytes |
| `CONNECTIONSTRING_CIPHERTEXT` | Payload de la cadena Azure SQL (API en el host y herramientas EF) |
| `CONNECTIONSTRING_CIPHERTEXT_DOCKER` | **El mismo** payload Azure SQL. Compose copia esta variable a `CONNECTIONSTRING_CIPHERTEXT` dentro del contenedor API |

El resto de variables obligatorias de la API no cambia: `JWT_SECRET`, `JWT_ISSUER`, `JWT_AUDIENCE`, `AUTH_RETRY_MAX_ATTEMPTS`, `AUTH_RETRY_BASE_DELAY_MS`. En Compose también `SWAGGER_ENABLED`. Detalle: [`despliegue.md`](despliegue.md) sección 3.

No deje la cadena en claro en `.env`. No inyecte `Password=` en variables de la API.

Usuario sembrado de la aplicación (no es el login de Azure SQL): `operador` / `Operador.2026!`.

## 5. API y SPA contra la base existente

URLs locales (igual que Compose):

| Pieza | URL |
| --- | --- |
| SPA | http://localhost:4200 |
| API | http://localhost:5080 |
| Liveness | `GET http://localhost:5080/health/live` |
| Readiness | `GET http://localhost:5080/health/ready` |
| Salud agregada | `GET http://localhost:5080/health` |
| Swagger (`SWAGGER_ENABLED=true`) | http://localhost:5080/swagger |

Al arrancar, la API espera SQL, aplica `Database.Migrate()`, ejecuta el seed insert-only y marca readiness. Eso solo ocurre si hay camino de red y credenciales válidas.

El SPA consulta la salud al iniciar y luego cada `HEALTHCHECK_INTERVAL_MINUTES` minutos (default **5**). En Compose, nginx escribe `config.json`. En `ng serve` el valor sale de `frontend/public/config.json`.

### 5.1 API en el host

```powershell
cd C:\FastAndFurious
# .env debe tener CONNECTIONSTRING_AES_KEY y CONNECTIONSTRING_CIPHERTEXT de la cadena Azure SQL
$env:ASPNETCORE_ENVIRONMENT = "Development"
cd backend
dotnet run --project src/FastAndFurious.Api
```

No hace falta el contenedor `sqlserver` de Compose en este camino. Si el firewall no admite la IP del host, o si falta la contraseña de `adminDB`, el arranque fallará al conectar.

### 5.2 Docker: API + SPA

`docker-compose.yml` actual:

- La API depende de `sqlserver` healthy.
- El contenedor API recibe `CONNECTIONSTRING_CIPHERTEXT_DOCKER`, no el ciphertext del host.

Para no usar la SQL local, cifre la cadena Azure en **las dos** variables de ciphertext y arranque sin dependencias:

```powershell
cd C:\FastAndFurious
docker compose -f docker-compose.yml up --build --no-deps api spa
```

`--no-deps` evita levantar `fastandfurious-sqlserver`. Sigue haciendo falta `.env` con JWT, AES y `CONNECTIONSTRING_CIPHERTEXT_DOCKER`.

`docker compose -f docker-compose.yml up --build` (sin `--no-deps`) **sigue** arrancando SQL Server local y espera su healthcheck, aunque el ciphertext apunte a Azure.

El contenedor API sale a Internet con la red de Docker. El servidor Azure admite ese tráfico solo si el acceso público y el firewall lo permiten para esa IP de salida.

SPA: http://localhost:4200 . API: http://localhost:5080 .

### 5.3 Comprobar salud

```powershell
Invoke-WebRequest -Uri http://localhost:5080/health/live -UseBasicParsing
Invoke-WebRequest -Uri http://localhost:5080/health/ready -UseBasicParsing
Invoke-WebRequest -Uri http://localhost:5080/health -UseBasicParsing
```

- `/health/live` → 200 si el proceso está arriba (no consulta la base).
- `/health/ready` → 200 solo después de migrar, sembrar y comprobar SQL.
- `/health` → reporte agregado, incluida la base.

Si ready no llega a 200, revise primero la conectividad (sección 2), luego que el ciphertext corresponda a la clave AES y a la cadena con `adminDB`.

## 6. Relación con Terraform

El root module en `terraform/` **reutiliza** `rg-sql-dev-eastus`, `sql-fastandfurious-dev` y la base `FastAndFurious` mediante data sources. Un apply crearía el resource group de demo y el resto del runtime (ACR, Container Apps, Service Bus, Storage, Insights). **No** crea otro servidor SQL ni otra base `FastAndFurious`, y **no** cambia firewall ni acceso público de esta SQL.

`sql_administrator_login` default es `adminDB`. La contraseña sigue siendo un input obligatorio para el output sensible de cadena; no se inventa. Detalle: [`terraform.md`](terraform.md).

## 7. Qué no hacer

- No cree otro servidor o otra base Azure SQL.
- No ejecute `terraform destroy` de la SQL existente: el módulo no la administra como recurso.
- No cambie firewall, acceso público, VNet ni private endpoints desde esta guía.
- No commitee `.env`, la contraseña de `adminDB`, la clave AES ni el ciphertext de Azure.
- No inyecte la cadena SQL en claro en la API.
- No use la contraseña de `sa` de Docker (`FastAndFurious_2026!`) contra Azure SQL.

## 8. Problemas frecuentes

**Timeout o error de red al conectar.**  
Compruebe acceso público, firewall e IP de cliente con los comandos de solo lectura de la sección 1. No abra el firewall desde esta guía.

**La API no arranca por AES.**  
Faltan `CONNECTIONSTRING_CIPHERTEXT` / `CONNECTIONSTRING_AES_KEY`, la clave no es Base64 de 32 bytes, o el payload no corresponde a esa clave. En Docker el contenedor usa `CONNECTIONSTRING_CIPHERTEXT_DOCKER`.

**Login SQL rechazado.**  
Usuario documentado: `adminDB`. La contraseña la aporta el operador al cifrar. Un ciphertext generado con otra contraseña descifra, pero SQL rechaza el login.

**Compose sigue levantando SQL Server local.**  
El servicio `api` declara `depends_on: sqlserver`. Use `--no-deps` (sección 5.2) o el flujo local de [`despliegue.md`](despliegue.md).

**Quiere el demo local ya.**  
Compose con SQL Server 2022 sigue siendo el despliegue local que puede quedar healthy en http://localhost:4200 y http://localhost:5080, sin depender de Azure SQL.
