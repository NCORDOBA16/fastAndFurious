# Terraform Azure — ambiente demo

Root module único, estado local y un solo ambiente de demostración (T-07, T-08, T-15, HT-10, ADR-013).

**Esta fase no aplica Terraform a ninguna suscripción.** El código queda listo para un apply posterior.

Este módulo **reutiliza** la Azure SQL ya existente `FastAndFurious` en `sql-fastandfurious-dev` (`rg-sql-dev-eastus`). No crea un segundo servidor ni una segunda base. El resource group de demo (`rg-faf-demo` con los defaults) aloja ACR, Container Apps, Service Bus, Storage e Insights. Inventario, cifrado de la cadena y red de la base existente: [`guides/azure-sql.md`](../guides/azure-sql.md).

## Qué crea

| Recurso | Detalle |
| --- | --- |
| Resource group | Un RG para el ambiente `demo` |
| ACR | Imágenes de API, SPA y workers |
| Container Apps | API, SPA, worker PDF, worker DIAN stub, worker notificación stub, worker auditoría |
| Azure SQL | Data sources de la base existente `FastAndFurious` en `sql-fastandfurious-dev`. No crea servidor, base ni reglas de firewall |
| Service Bus | Namespace Standard, topics, subscriptions y DLQ nativa |
| Storage Account | Contenedores privados `auth-logs` y `pdfs`, versionado, lifecycle 90 días |
| Observabilidad | Log Analytics + Application Insights |
| Secretos | Secretos de Container Apps referenciados por env. Sin Key Vault (T-09 B) |

Coreografía Service Bus (T-06):

- `venta-registrada` → subscriptions `pdf` y `auditoria`
- `pdf-generado` → subscription `dian`
- `factura-validada` → subscription `notificacion`

Cada subscription tiene `max_delivery_count = 10` y dead-letter cuando el mensaje expira. La DLQ es la nativa de Service Bus (`/$deadletterqueue`).

Red: ACR, Container Apps, Service Bus y Storage quedan públicos con TLS. Este módulo no modifica el acceso público, el firewall ni los private endpoints de la SQL existente.

## API al arrancar

El contenedor de la API recibe `CONNECTIONSTRING_CIPHERTEXT`, `CONNECTIONSTRING_AES_KEY` y las variables obligatorias (`JWT_*`, `AUTH_RETRY_*`, seed, CORS, cookies). La API descifra la cadena SQL con AES-256-GCM al iniciar; no recibe la cadena en claro. Igual que en local, aplica `Database.Migrate()` y el seed idempotente. Terraform no crea la base y no ejecuta migraciones.

Construya la cadena de la base existente (FQDN `sql-fastandfurious-dev.database.windows.net`, login `adminDB` y la contraseña que aporta el operador), cífrela con `scripts/encrypt-connection-string.ps1` y pase el payload y la clave en `connectionstring_ciphertext` y `connectionstring_aes_key`.

`COOKIE_SAMESITE=None` y `COOKIE_SECURE=true` porque SPA y API quedan en orígenes HTTPS distintos. `CORS_ORIGINS` apunta al FQDN del SPA.

## Imágenes

Por defecto `use_placeholder_images = true`: las Container Apps usan la imagen pública de ejemplo de Azure. Así un apply posterior puede crear la infraestructura antes de publicar imágenes.

Cuando las imágenes estén en ACR:

1. `terraform output acr_login_server`
2. Build y push: `api`, `spa`, `worker-pdf`, `worker-dian`, `worker-notification`, `worker-audit`
3. Apply de nuevo con `use_placeholder_images = false`

La API y el SPA ya tienen Dockerfile. Los workers de saga aún no; el módulo igual declara sus Container Apps. El nginx del SPA en Compose reenvía `/api` a `http://api:8080`. En Azure, SPA y API quedan en FQDN distintos: la imagen del SPA debe apuntar al API (`API_BASE_URL` ya se inyecta) o el apply de demo puede seguir con la imagen placeholder hasta ese ajuste.

## Estado local

El backend es local (default de Terraform). No commitear:

- `terraform.tfstate`
- `terraform.tfstate.backup`
- `.terraform/`
- `terraform.tfvars` con secretos

`.terraform.lock.hcl` sí se conserva en el repo cuando se genere.

## Cómo ejecutar más adelante

Requisitos: Terraform >= 1.14, Azure CLI autenticado (`az login`) y una suscripción (`ARM_SUBSCRIPTION_ID`).

```powershell
cd C:\FastAndFurious\terraform
copy terraform.tfvars.example terraform.tfvars
# Edite jwt_secret y sql_administrator_password. No commitee terraform.tfvars.

terraform init
terraform fmt -recursive
terraform validate
terraform plan
# terraform apply   # solo cuando se autorice aplicar a una suscripción
```

Validación sin backend remoto ni apply:

```powershell
cd C:\FastAndFurious\terraform
terraform init -backend=false
terraform validate
```

Secretos por entorno, sin archivo tfvars:

```powershell
$env:TF_VAR_jwt_secret = "<secreto-de-al-menos-32-caracteres>"
$env:TF_VAR_sql_administrator_password = "<password-azure-sql>"
```

`sql_allowed_client_ips` y `sql_sku_name` se conservan por compatibilidad de tfvars. Este módulo no las aplica: no abre firewall ni cambia el SKU de la base existente.

## Variables sensibles

- `jwt_secret`
- `sql_administrator_password`
- `seed_password`
- `connectionstring_aes_key`
- `connectionstring_ciphertext`

No hay valores por defecto para `jwt_secret`, `sql_administrator_password`, `connectionstring_aes_key` ni `connectionstring_ciphertext`.
