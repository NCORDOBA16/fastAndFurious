# Guía de ejecución Terraform — FastAndFurious

Documento para quien revisa el IaC. Siga los pasos en orden. El root module vive en `terraform/`. Decisiones cerradas: estado local (T-07), un solo ambiente `demo` (T-08), un root module (T-15). **Esta fase no aplica Terraform a ninguna suscripción** (T-11). `terraform apply` y `terraform destroy` solo cuando haya autorización explícita.

Detalle del módulo: [`terraform/README.md`](../terraform/README.md). Guía general de despliegue: [`despliegue.md`](despliegue.md). Azure SQL **ya creada** (reutilizar, no duplicar): [`azure-sql.md`](azure-sql.md).

## 0. Base existente frente al módulo (leer antes de plan o apply)

Ya existe Azure SQL de este trabajo. El root module la **lee** con data sources y **no** crea otro servidor ni otra base.

| | Base existente (reutilizar) | Lo que crea este módulo |
| --- | --- | --- |
| Resource group | `rg-sql-dev-eastus` (data source) | `rg-faf-demo` (según `project_name` / `environment`) para el resto del runtime |
| Servidor | `sql-fastandfurious-dev` (data source) | Ningún servidor SQL nuevo |
| FQDN | `sql-fastandfurious-dev.database.windows.net` | El mismo FQDN, vía `sql_server_fqdn` |
| Base | `FastAndFurious` (Online, Basic) | Ninguna base nueva; `sql_database_name` default `FastAndFurious` |
| Login | `adminDB` | `sql_administrator_login` (default `adminDB`) solo para el output de cadena |
| Región reportada | `centralus` | `location` (default `eastus`) aplica a los recursos nuevos, no a la SQL existente |
| Red | Ver [`azure-sql.md`](azure-sql.md). Este módulo no cambia acceso público, firewall ni private endpoints | No declara reglas de firewall SQL |
| TLS | 1.2 | 1.2 en los servicios que sí crea |

Cuenta Azure CLI de este trabajo: `richard.narvaez1231@hotmail.com`.

Un `terraform apply` de este módulo **no** debe crear una segunda SQL. Sigue haciendo falta autorización explícita, los cuatro secretos y la contraseña de `adminDB` para cifrar la cadena. Esta guía no inventa esos valores.

La cadena se cifra igual (AES-256-GCM) con el FQDN ya conocido. La contraseña de `adminDB` la suministra el operador al cifrar y no se commitea. Procedimiento: [`azure-sql.md`](azure-sql.md).

## 1. Prerrequisitos

| Herramienta | Requisito | Comprobación |
| --- | --- | --- |
| Terraform | `>= 1.14.0, < 2.0.0` (`terraform/terraform.tf`) | `terraform version` |
| Azure CLI | Instalado. Hace falta para `plan` futuro y para un apply autorizado | `az version` |
| Suscripción Azure | Cuenta con permiso para crear recursos en la suscripción de demo | `az account show` |
| .NET SDK 10 | Solo para cifrar la cadena SQL con el script del repo | `dotnet --version` (desde `backend/`) |

Proveedores fijados en `.terraform.lock.hcl`: `hashicorp/azurerm` **4.81.0** (`~> 4.0`) y `hashicorp/random` **3.9.1** (`~> 3.6`).

### Terraform en el PATH frente a la versión del módulo

En esta máquina, `terraform` del PATH apunta a `C:\terraform\terraform.exe` y reporta **1.13.2**. El módulo exige **>= 1.14.0**. Con 1.13.2, `init`, `validate` y `plan` fallan con:

```text
Error: Unsupported Terraform Core version
This configuration does not support Terraform version 1.13.2.
```

Use un binario **1.14.0 o superior** (en esta máquina hay **1.17.3** en `%LOCALAPPDATA%\fastandfurious-terraform\terraform.exe`).

Opción A — anteponer el portable al PATH de la sesión:

```powershell
$env:PATH = "$env:LOCALAPPDATA\fastandfurious-terraform;$env:PATH"
terraform version
```

Debe mostrar `Terraform v1.17.3` (o cualquier `1.14.x` / `1.15.x` / `1.16.x` / `1.17.x`).

Opción B — invocar el ejecutable por ruta absoluta:

```powershell
& "$env:LOCALAPPDATA\fastandfurious-terraform\terraform.exe" version
```

Opción C — si no existe esa carpeta, descargue un zip Windows amd64 **>= 1.14.0** desde [releases de HashiCorp](https://releases.hashicorp.com/terraform/), extráigalo y anteponga esa carpeta al PATH. Confirme con `terraform version` antes de seguir.

No cambie `required_version` del módulo para acomodar 1.13.2.

### Azure CLI y suscripción

`fmt` y `validate` no necesitan sesión de Azure. `plan` (y un apply autorizado) sí.

```powershell
az login
az account show
az account list --output table
az account set --subscription "<nombre-o-id-de-la-suscripcion>"
```

El provider `azurerm` no declara `subscription_id` en `providers.tf`: usa la suscripción activa de Azure CLI. También puede fijar `ARM_SUBSCRIPTION_ID` en el entorno de la sesión.

## 2. Qué crea el root module

Un resource group de demo y los recursos del runtime Azure (ADR-013, HT-10). Nombres con prefijo `faf-demo` y, donde Azure exige unicidad global, un sufijo aleatorio de 8 caracteres.

| Recurso Terraform | Qué es |
| --- | --- |
| `random_string.suffix` | Sufijo para ACR, Service Bus y Storage |
| `azurerm_resource_group.main` | `rg-faf-demo` |
| `data.azurerm_resource_group.existing_sql` | Lee `rg-sql-dev-eastus` |
| `data.azurerm_mssql_server.existing` | Lee `sql-fastandfurious-dev` |
| `data.azurerm_mssql_database.existing` | Lee la base `FastAndFurious` |
| `azurerm_user_assigned_identity.container_apps` | Identidad `id-faf-demo-apps` para pull de ACR |
| `azurerm_container_registry.main` | ACR (SKU `acr_sku`, default Basic). Admin deshabilitado |
| `azurerm_role_assignment.acr_pull` | Rol `AcrPull` de esa identidad sobre el ACR |
| `azurerm_log_analytics_workspace.main` | `log-faf-demo`, retención `log_retention_days` |
| `azurerm_application_insights.main` | `appi-faf-demo`, ligado al workspace |
| `azurerm_container_app_environment.main` | Entorno `cae-faf-demo`, logs a Log Analytics |
| `azurerm_container_app.api` | API, ingress HTTPS, puerto 8080 |
| `azurerm_container_app.spa` | SPA, ingress HTTPS, puerto 80 |
| `azurerm_container_app.worker` | Cuatro apps: `pdf`, `dian`, `notificacion`, `auditoria` |
| `azurerm_servicebus_namespace.main` | Namespace Standard, TLS 1.2 |
| `azurerm_servicebus_topic.main` | Topics `venta-registrada`, `pdf-generado`, `factura-validada` |
| `azurerm_servicebus_subscription.main` | Subscriptions `pdf`, `auditoria`, `dian`, `notificacion` |
| `azurerm_storage_account.main` | Storage LRS, TLS 1.2, versionado, retención 7 días |
| `azurerm_storage_container.auth_logs` | Contenedor privado `auth-logs` |
| `azurerm_storage_container.pdfs` | Contenedor privado `pdfs` |
| `azurerm_storage_management_policy.main` | Borra blobs, snapshots y versiones a los 90 días |

Coreografía Service Bus:

- `venta-registrada` → `pdf` y `auditoria`
- `pdf-generado` → `dian`
- `factura-validada` → `notificacion`

Cada subscription usa `max_delivery_count = 10` y dead-letter al expirar. La DLQ es la nativa (`/$deadletterqueue`).

Secretos: Container Apps + variables de entorno. El módulo no crea Key Vault.

La API recibe, entre otras, `CONNECTIONSTRING_CIPHERTEXT` y `CONNECTIONSTRING_AES_KEY` (secretos de la Container App alimentados por `connectionstring_ciphertext` y `connectionstring_aes_key`). Descifrará AES-256-GCM al arrancar. Terraform no crea la base; las migraciones y el seed los aplica la API. `COOKIE_SAMESITE=None`, `COOKIE_SECURE=true`, `CORS_ORIGINS` apunta al FQDN HTTPS del SPA.

## 3. Copiar el archivo de ejemplo

Trabaje en PowerShell. Use el Terraform **>= 1.14.0** del paso 1.

```powershell
cd C:\FastAndFurious\terraform
copy terraform.tfvars.example terraform.tfvars
```

Edite `terraform.tfvars` en local. Ese archivo contiene secretos y **no se commitea** (`.gitignore` ignora `*.tfvars` y conserva `*.tfvars.example`).

El ejemplo trae placeholders. Sustituya al menos los cuatro secretos sin default antes de un `plan` real o de un apply autorizado.

## 4. Variables y secretos

Nombres tomados de `terraform/variables.tf`. Las variables de entorno del contenedor (`CONNECTIONSTRING_CIPHERTEXT`, `CONNECTIONSTRING_AES_KEY`, `JWT_SECRET`, etc.) **no** son inputs de Terraform: el módulo las inyecta a partir de estas variables.

### 4.1 Obligatorias (sin default)

Hacen falta para `terraform plan` y para un apply autorizado. `fmt` y `validate` pueden completarse sin ellas.

| Variable | Obligatoria | Default | Ejemplo | Secreto | Notas |
| --- | --- | --- | --- | --- | --- |
| `jwt_secret` | Sí | Ninguno | `replace-with-a-32-character-minimum-secret` | Sí | Mínimo 32 caracteres. Llega a la API como `JWT_SECRET`. |
| `sql_administrator_password` | Sí | Ninguno | `ReplaceWithStrongP@ss1` | Sí | Contraseña de `adminDB` de la base existente. Terraform no crea ni rota el servidor. Longitud >= 8. No invente este valor. |
| `connectionstring_aes_key` | Sí | Ninguno | `replace-with-base64-of-32-byte-aes-key` | Sí | Base64 de 32 bytes. Llega a la API como `CONNECTIONSTRING_AES_KEY`. |
| `connectionstring_ciphertext` | Sí | Ninguno | `replace-with-aes-256-gcm-base64-payload` | Sí | Payload AES-256-GCM en Base64. Llega a la API como `CONNECTIONSTRING_CIPHERTEXT`. Genérelo con `scripts/encrypt-connection-string.ps1`. |

También puede pasarlas por entorno, sin archivo:

```powershell
$env:TF_VAR_jwt_secret = "<secreto-de-al-menos-32-caracteres>"
$env:TF_VAR_sql_administrator_password = "<password-azure-sql>"
$env:TF_VAR_connectionstring_aes_key = "<base64-de-32-bytes>"
$env:TF_VAR_connectionstring_ciphertext = "<payload-aes-256-gcm>"
```

### 4.2 Cómo obtener `connectionstring_aes_key` y `connectionstring_ciphertext`

Formato que espera la API (igual que en local):

- `connectionstring_aes_key`: Base64 de exactamente 32 bytes.
- `connectionstring_ciphertext`: Base64 de `nonce (12 bytes) || ciphertext || tag (16 bytes)`.
- Texto plano: UTF-8 de la cadena Azure SQL.

La base reutilizada tiene FQDN `sql-fastandfurious-dev.database.windows.net` y login `adminDB` ([`azure-sql.md`](azure-sql.md)). No hace falta un apply para conocer esos datos.

Para `fmt` / `validate` / un `plan` de revisión bastan placeholders no vacíos. Para que la API de Container Apps arranque contra la SQL existente, cifre la cadena de esa base **antes** del apply. El FQDN ya se conoce; no hace falta un apply para construirlo:

```powershell
cd C:\FastAndFurious
powershell -File scripts/encrypt-connection-string.ps1 -GenerateKey
```

Guarde la clave Base64 en `connectionstring_aes_key`. Cifre la cadena de la base existente (sensible; no la pegue en el repo ni en tickets):

```powershell
cd C:\FastAndFurious
powershell -File scripts/encrypt-connection-string.ps1 -Plaintext "Server=tcp:sql-fastandfurious-dev.database.windows.net,1433;Initial Catalog=FastAndFurious;Persist Security Info=False;User ID=adminDB;Password=<password-adminDB>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" -Key "<connectionstring_aes_key>"
```

Ponga el payload en `connectionstring_ciphertext`. Tras un apply autorizado también puede leer `terraform output -raw sql_connection_string` (sensible) si ya suministró `sql_administrator_password`.

La cadena en claro usa el formato de `local.sql_connection_string`:

```text
Server=tcp:<sql_server_fqdn>,1433;Initial Catalog=<sql_database_name>;Persist Security Info=False;User ID=<sql_administrator_login>;Password=<sql_administrator_password>;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
```

### 4.3 Opcionales (tienen default)

El example ya incluye las no secretas habituales. Puede omitir el resto y Terraform usará el default.

| Variable | Obligatoria | Default | Ejemplo | Secreto | Notas |
| --- | --- | --- | --- | --- | --- |
| `acr_sku` | No | `Basic` | `Basic` | No | Valores: `Basic`, `Standard`, `Premium`. |
| `auth_retry_base_delay_ms` | No | `200` | `200` | No | Entero > 0. API: `AUTH_RETRY_BASE_DELAY_MS`. |
| `auth_retry_max_attempts` | No | `3` | `3` | No | Entero > 0. API: `AUTH_RETRY_MAX_ATTEMPTS`. |
| `container_image_tag` | No | `demo` | `demo` | No | Tag cuando `use_placeholder_images = false`. |
| `environment` | No | `demo` | `demo` | No | Solo admite `demo`. |
| `jwt_audience` | No | `FastAndFurious.Spa` | `FastAndFurious.Spa` | No | API: `JWT_AUDIENCE`. |
| `jwt_issuer` | No | `FastAndFurious` | `FastAndFurious` | No | API: `JWT_ISSUER`. |
| `location` | No | `eastus` | `eastus` | No | Región de todos los recursos. |
| `log_retention_days` | No | `30` | `30` | No | Retención de Log Analytics. |
| `project_name` | No | `faf` | `faf` | No | 3 a 8 letras minúsculas. |
| `seed_password` | No | `Operador.2026!` | `Operador.2026!` | Sí | API: `SEED_PASSWORD`. Cámbielo si no quiere el default de demo. |
| `seed_username` | No | `operador` | `operador` | No | API: `SEED_USERNAME`. |
| `existing_sql_resource_group_name` | No | `rg-sql-dev-eastus` | `rg-sql-dev-eastus` | No | Resource group de la SQL existente. |
| `existing_sql_server_name` | No | `sql-fastandfurious-dev` | `sql-fastandfurious-dev` | No | Servidor SQL existente. |
| `sql_administrator_login` | No | `adminDB` | `adminDB` | No | Login de la SQL existente. Solo entra en el output de cadena. |
| `sql_allowed_client_ips` | No | `[]` | `[]` | No | Conservada por compatibilidad. El módulo no crea reglas de firewall en la SQL existente. |
| `sql_database_name` | No | `FastAndFurious` | `FastAndFurious` | No | Nombre de la base existente. |
| `sql_sku_name` | No | `S0` | `S0` | No | Conservada por compatibilidad. El módulo no cambia el SKU de la base existente (Basic). |
| `swagger_enabled` | No | `true` | `true` | No | API: `SWAGGER_ENABLED`. |
| `tags` | No | `{}` | `{ Owner = "demo" }` | No | Se fusionan con `Environment`, `ManagedBy` y `Project`. |
| `use_placeholder_images` | No | `true` | `true` | No | Ver sección 7. |

Este módulo no abre Azure SQL a IPs de cliente. Cualquier cambio de firewall de la base existente queda fuera de Terraform.

Terraform **no** declara `HEALTHCHECK_INTERVAL_MINUTES` ni `MSSQL_SA_PASSWORD`. El runtime Azure usa Azure SQL, no el `sa` de Docker.

## 5. Comandos: init, fmt, validate, plan

Ejecute siempre desde `C:\FastAndFurious\terraform` y con Terraform **>= 1.14.0**.

### 5.1 Revisión de esta fase (sin apply)

No hace falta `az login`. No cree recursos en Azure.

```powershell
cd C:\FastAndFurious\terraform
terraform init -backend=false
terraform fmt -recursive
terraform validate
```

`fmt -recursive` reescribe archivos `.tf` al estilo canónico. Para solo comprobar: `terraform fmt -recursive -check`.

### 5.2 Plan (cuando haya tfvars y sesión Azure)

`plan` exige las cuatro variables sin default y credenciales de Azure. **No aplica cambios.**

```powershell
cd C:\FastAndFurious\terraform
copy terraform.tfvars.example terraform.tfvars
# Edite jwt_secret, sql_administrator_password, connectionstring_aes_key y connectionstring_ciphertext.

az login
az account set --subscription "<nombre-o-id-de-la-suscripcion>"

terraform init
terraform fmt -recursive
terraform validate
terraform plan
```

Revise el plan: resource group de demo, ACR, seis Container Apps, Service Bus, Storage, Log Analytics e Insights. Debe **leer** la SQL existente y **no** crear `azurerm_mssql_server`, `azurerm_mssql_database` ni una segunda base `FastAndFurious`.

### 5.3 Apply — solo con autorización explícita

```powershell
# terraform apply
```

Ejecute `terraform apply` únicamente si quien autoriza el despliegue lo pide de forma explícita **y** existen los secretos reales, incluida la contraseña de `adminDB` para cifrar la cadena de la base existente. Un apply crea recursos de pago en la suscripción (RG de demo, ACR, Container Apps, Service Bus, Storage, Insights). **No** debe crear otra Azure SQL. Reutilizar la base existente: [`azure-sql.md`](azure-sql.md).

## 6. Estado local

El backend es el local por defecto de Terraform. Tras un apply futuro, el estado queda en disco junto al módulo.

No commitee:

- `terraform.tfstate`
- `terraform.tfstate.backup`
- `terraform.tfstate.*`
- `.terraform/`
- `terraform.tfvars` (secretos)
- `*.tfplan`

`.gitignore` ya cubre esos patrones. `.terraform.lock.hcl` sí permanece en el repo.

El `.tfstate` guarda valores sensibles (`jwt_secret`, password de SQL, claves AES, cadenas de conexión). Trátelo como secreto: no lo copie a tickets, chats ni al control de versiones. Quien aplique en el futuro debe conservar el archivo en la máquina donde se ejecutó Terraform; sin él, el siguiente `plan` no reconoce los recursos ya creados.

## 7. `use_placeholder_images`

La variable existe en `variables.tf`, default `true`. El example también la deja en `true`.

Con `use_placeholder_images = true`, API, SPA y los cuatro workers usan la imagen pública `mcr.microsoft.com/azuredocs/containerapps-helloworld:latest`. Un apply posterior puede crear la infraestructura antes de publicar imágenes propias. En ese modo el módulo omite el bloque `registry` de ACR y las probes HTTP de la API (`/health/ready`).

Cuando las imágenes estén en ACR (solo tras un apply autorizado):

1. `terraform output acr_login_server`
2. Publique `api`, `spa`, `worker-pdf`, `worker-dian`, `worker-notification` y `worker-audit` con el tag `container_image_tag` (default `demo`).
3. Ponga `use_placeholder_images = false` y vuelva a aplicar, si sigue autorizado.

La API y el SPA ya tienen Dockerfile. Los workers de saga aún no; el módulo igual declara sus Container Apps. Con placeholder, esas apps muestran la página de ejemplo de Azure.

Imágenes reales cuando el flag es `false`:

- API: `<acr_login_server>/api:<container_image_tag>`
- SPA: `<acr_login_server>/spa:<container_image_tag>`
- Workers: `worker-audit`, `worker-dian`, `worker-notification`, `worker-pdf`

## 8. Outputs a revisar tras un apply futuro

Solo existen después de un apply. Consúltelos desde `terraform/`:

```powershell
terraform output
terraform output resource_group_name
terraform output api_fqdn
terraform output spa_fqdn
terraform output -raw sql_connection_string
```

| Output | Qué comprobar |
| --- | --- |
| `resource_group_name` | Coincide con `rg-faf-demo` (o el `project_name` elegido). |
| `acr_login_server` | Login server del ACR, necesario para push de imágenes. |
| `api_fqdn` | FQDN HTTPS de la API. Con imágenes reales: `https://<api_fqdn>/health/live`. |
| `spa_fqdn` | FQDN HTTPS del SPA. |
| `sql_server_fqdn` | FQDN de la SQL existente (`sql-fastandfurious-dev.database.windows.net`), puerto 1433. |
| `sql_database_name` | Base existente, default `FastAndFurious`. |
| `sql_connection_string` | **Sensible.** Cadena en claro para cifrar; la API no la recibe. |
| `servicebus_namespace_name` | Namespace de Service Bus. |
| `storage_account_name` | Storage de `auth-logs` y `pdfs`. |
| `application_insights_name` | Recurso de Insights. |
| `worker_names` | Mapa `pdf`, `dian`, `notificacion`, `auditoria` → nombre de cada Container App. |

Con `use_placeholder_images = true`, los FQDN responden con la página de ejemplo de Azure, no con la API ni el SPA de FastAndFurious.

## 9. Destroy — solo si aplicó y está autorizado

`terraform destroy` borra el resource group y los recursos del estado local. Úselo únicamente si **usted** (o el equipo) ejecutó un apply autorizado y tiene permiso explícito para eliminar el ambiente demo.

```powershell
cd C:\FastAndFurious\terraform
# terraform destroy
```

Requisitos: el mismo `terraform.tfvars` (o `TF_VAR_*`), la misma sesión Azure, el mismo `terraform.tfstate` y Terraform **>= 1.14.0**. Sin el `.tfstate` local, Terraform no sabe qué destruir.

Esta fase no aplica y por tanto no destruye nada en Azure.

## 10. Problemas frecuentes

**Versión de Terraform.**  
`terraform version` muestra `1.13.2` u otra menor que `1.14.0`. El error es `Unsupported Terraform Core version`. Anteponer `%LOCALAPPDATA%\fastandfurious-terraform` al PATH (sección 1) y repetir el comando. No baje `required_version`.

**Falta `terraform.tfvars` o las variables obligatorias.**  
`plan` responde `No value for required variable` para `jwt_secret`, `sql_administrator_password`, `connectionstring_aes_key` y/o `connectionstring_ciphertext`. Copie el example, rellene los cuatro valores, o expórtelos como `TF_VAR_<nombre>`. `jwt_secret` corto: `jwt_secret must be at least 32 characters.` Password SQL corto: `sql_administrator_password must be at least 8 characters.`

**`environment` distinto de `demo`.**  
`environment must be demo. This test uses a single demonstration environment.`

**`project_name` inválido.**  
Debe cumplir `^[a-z]{3,8}$`.

**Autenticación Azure.**  
`plan` o un apply autorizado fallan si no hay sesión (`Please run 'az login'`), si el token expiró, o si la suscripción activa no es la de demo. Ejecute `az login`, `az account show` y `az account set --subscription "<nombre-o-id>"`. Confirme que la cuenta puede crear recursos en esa suscripción. `fmt` y `validate` no requieren login.

**Suscripción incorrecta o `ARM_SUBSCRIPTION_ID` desfasado.**  
Si `ARM_SUBSCRIPTION_ID` apunta a otra suscripción, el provider ignora la cuenta que usted cree activa en CLI. Alinee la variable de entorno con `az account show` o bórrela y deje que Azure CLI decida.

**Password de Azure SQL incorrecto.**  
Terraform solo valida longitud >= 8 y no crea el servidor. Si la contraseña de `adminDB` no coincide, el output de cadena y el ciphertext quedan inservibles aunque el apply del resto del stack termine.

**Placeholders de cifrado en un apply que deba arrancar la API.**  
`connectionstring_aes_key` y `connectionstring_ciphertext` solo exigen texto no vacío en Terraform. La API exige Base64 de 32 bytes y un payload AES-256-GCM válido. Tras el apply, cifre `sql_connection_string` (sección 4.2) y vuelva a aplicar solo con autorización.

**`terraform init` sin red.**  
`init` descarga los providers del lock file (`azurerm` 4.81.0, `random` 3.9.1). Sin acceso a `registry.terraform.io` el init falla. Reintente con red.

**Estado local perdido.**  
Si se borra `terraform.tfstate` después de un apply, el siguiente `plan` intentará crear de nuevo recursos que ya existen en Azure. Conserve el `.tfstate` en la máquina de apply y no lo suba al repositorio.
