# Inventario de recursos — local y Azure

**Fecha de verificación Azure:** 27 de diciembre de 2026.  
**Cuenta CLI:** `richard.narvaez1231@hotmail.com`  
**Suscripción vista:** `Azure subscription 1` (`az account show`).  
**Método:** `az account show`, `az group list`, `az resource list`, `az sql server/db/firewall`, `az containerapp list/show` (solo nombres de env y valores no secretos), `az acr repository list`, `az servicebus topic list`, `az storage container list`, outputs no sensibles de `terraform/terraform.tfstate`, y HTTP a los FQDN públicos.

No se ejecutó `terraform apply` ni `destroy` en esta revisión. No se imprimieron secretos.

## 1. Resumen

| Plano | Qué hay |
| --- | --- |
| Local Compose | SQL Server 2022, API .NET, SPA nginx. Puertos `127.0.0.1:1433`, `:5080`, `:4200`. |
| Azure SQL | **Reutilizada.** No la crea el root module. RG `rg-sql-dev-eastus`, servidor `sql-fastandfurious-dev`, base `FastAndFurious`, login `adminDB`. |
| Azure demo | **Creado** en `rg-faf-demo` (eastus): ACR, identidad, Container Apps Environment, 6 Container Apps, Service Bus, Storage, Log Analytics, Insights. |
| Terraform state | Local, `terraform.tfstate` serial 35, Terraform 1.17.3. Gitignored. |

La formalización (`T-11 A`, `definicion/`) decía que esta fase **no aplicaba** Terraform. El estado actual **sí** tiene apply: recursos vivos y state local. Documentar el hecho; no reabrir el apply.

## 2. Local

| Recurso | Nombre / URL | Notas |
| --- | --- | --- |
| SPA `ng serve` o Compose | http://localhost:4200 | Compose publica `127.0.0.1:4200→80` |
| API host o Compose | http://localhost:5080 | Compose publica `127.0.0.1:5080→8080` |
| SQL Server Compose | `127.0.0.1:1433`, contenedor `fastandfurious-sqlserver` | Imagen `mcr.microsoft.com/mssql/server:2022-CU16-ubuntu-22.04` |
| Contenedor API | `fastandfurious-api` | Healthcheck `GET /health/ready` |
| Contenedor SPA | `fastandfurious-spa` | nginx; proxy `/api` → `http://api:8080` |
| Volúmenes | `sqlserver-data`, `api-saga-data`, `api-auth-logs` | `down` conserva; `down -v` borra |
| Swagger | http://localhost:5080/swagger | Requiere `SWAGGER_ENABLED=true` |
| Health | `/health/live`, `/health/ready`, `/health` | Anónimos, Response Pattern |

## 3. Azure SQL reutilizada (no creada por Terraform)

Verificado con Azure CLI.

| Dato | Valor |
| --- | --- |
| Resource group | `rg-sql-dev-eastus` (el nombre dice eastus) |
| Servidor | `sql-fastandfurious-dev` |
| FQDN | `sql-fastandfurious-dev.database.windows.net` |
| Región real del servidor y de la base | **`centralus`** |
| Base | `FastAndFurious`, estado `Online`, SKU **`Basic`** |
| Login | `adminDB` |
| TLS mínimo | `1.2` |
| Acceso público | **`Enabled`** |
| Firewall | `AllowAllWindowsAzureIps` (`0.0.0.0`–`0.0.0.0`) y regla de cliente `ClientIPAddress_2026-12-27_2-54-55` (`200.118.81.53`) |
| Private endpoints / VNet | No inspeccionados de nuevo en esta pasada; la guía `guides/azure-sql.md` documenta ninguno. **No re-verificado aquí.** |

Otros recursos en el mismo RG, **fuera del root module**:

| Recurso | Tipo | Relación con este repo |
| --- | --- | --- |
| `sql-fastandfurious-dev/master` | Base sistema | Implícita del servidor |
| `acrfastandfuriousdev` | ACR en `centralus` | **No** es el ACR del demo (`acrfafdemoja4dop2c`). Origen no determinado en esta revisión. |

La API Azure respondió `/health/ready` 200 con `startup: Migraciones y seed verificados` y `database: Healthy`. Eso implica conectividad desde Container Apps a esta SQL en el momento de la verificación. La contraseña de `adminDB` no se leyó.

`guides/despliegue.md` sección 10 todavía dice acceso público **Disabled**. Esa frase está desactualizada respecto a la CLI de esta sesión y respecto a `guides/azure-sql.md`.

## 4. Resource group de demo `rg-faf-demo` (eastus)

Creado por Terraform (`azurerm_resource_group.main`). Inventario CLI:

| Recurso | Tipo | Origen |
| --- | --- | --- |
| `rg-faf-demo` | Resource group | Terraform |
| `acrfafdemoja4dop2c` | Container Registry | Terraform (`acr` + sufijo `ja4dop2c`) |
| `id-faf-demo-apps` | User assigned identity | Terraform; `AcrPull` |
| `cae-faf-demo` | Container Apps Environment | Terraform |
| `ca-faf-demo-api` | Container App | Terraform |
| `ca-faf-demo-spa` | Container App | Terraform |
| `ca-faf-demo-pdf` | Container App worker | Terraform |
| `ca-faf-demo-dian` | Container App worker | Terraform |
| `ca-faf-demo-notificacion` | Container App worker | Terraform |
| `ca-faf-demo-auditoria` | Container App worker | Terraform |
| `sb-faf-demo-ja4dop2c` | Service Bus namespace | Terraform |
| `stfafdemoja4dop2c` | Storage account | Terraform |
| `log-faf-demo` | Log Analytics | Terraform |
| `appi-faf-demo` | Application Insights | Terraform |
| `Application Insights Smart Detection` | Action group | Aparece en el RG; **no** está en el state de Terraform. Probable creación automática de Insights. |

Sufijo aleatorio del state: `ja4dop2c`. Coincide con ACR, Service Bus y Storage.

### 4.1 URLs y imágenes (verificado)

| App | FQDN / ingress | Imagen | Estado |
| --- | --- | --- | --- |
| SPA | https://ca-faf-demo-spa.icypond-15519cda.eastus.azurecontainerapps.io | `acrfafdemoja4dop2c.azurecr.io/spa:demo` | Running; HTTP 200; título `FastAndFurious — Admisión logística` |
| API | https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io | `acrfafdemoja4dop2c.azurecr.io/api:demo` | Running; live/ready/health 200; Swagger 200 |
| pdf | sin ingress | `.../worker-pdf:demo` | Running |
| dian | sin ingress | `.../worker-dian:demo` | Running |
| notificacion | sin ingress | `.../worker-notification:demo` | Running |
| auditoria | sin ingress | `.../worker-audit:demo` | Running |

ACR login server: `acrfafdemoja4dop2c.azurecr.io`. Repositorios: `api`, `spa`, `worker-audit`, `worker-dian`, `worker-notification`, `worker-pdf`.

`config.json` del SPA Azure:

```json
{
  "healthcheckIntervalMinutes": 5,
  "apiBaseUrl": "https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io"
}
```

Sondas de la API: startup y readiness HTTP `/health/ready` puerto 8080.

### 4.2 Service Bus y Storage (verificado)

Topics: `venta-registrada`, `pdf-generado`, `factura-validada`.  
Contenedores Blob: `auth-logs`, `pdfs`.

Que existan no implica que la API los use. Ver [limitaciones-y-riesgos.md](limitaciones-y-riesgos.md).

### 4.3 Data sources Terraform (reuso)

| Data source | Lee |
| --- | --- |
| `data.azurerm_resource_group.existing_sql` | `rg-sql-dev-eastus` |
| `data.azurerm_mssql_server.existing` | `sql-fastandfurious-dev` |
| `data.azurerm_mssql_database.existing` | `FastAndFurious` |

No hay `azurerm_mssql_server` ni `azurerm_mssql_database` administrados. Un `destroy` del state **no** debe borrar la SQL existente. El módulo tampoco administra firewall ni SKU.

## 5. Qué creó Terraform vs qué reutilizó

| Recurso | Acción |
| --- | --- |
| SQL Server, base, firewall, RG de SQL | Reutilizado (data sources / preexistente) |
| ACR `acrfastandfuriousdev` | Preexistente, no gestionado por este módulo |
| RG demo, ACR demo, identidad, CAE, 6 apps, Service Bus, Storage, Log Analytics, Insights | Creado por el root module (presente en state y en Azure) |
| Action group Smart Detection | No está en el código Terraform |

## 6. Outputs Terraform (nombres, no secretos)

| Output | Valor verificado |
| --- | --- |
| `resource_group_name` | `rg-faf-demo` |
| `acr_login_server` | `acrfafdemoja4dop2c.azurecr.io` |
| `api_fqdn` | `ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io` |
| `spa_fqdn` | `ca-faf-demo-spa.icypond-15519cda.eastus.azurecontainerapps.io` |
| `sql_server_fqdn` | `sql-fastandfurious-dev.database.windows.net` |
| `sql_database_name` | `FastAndFurious` |
| `servicebus_namespace_name` | `sb-faf-demo-ja4dop2c` |
| `storage_account_name` | `stfafdemoja4dop2c` |
| `application_insights_name` | `appi-faf-demo` |
| `worker_names` | `ca-faf-demo-pdf`, `ca-faf-demo-dian`, `ca-faf-demo-notificacion`, `ca-faf-demo-auditoria` |

## 7. Comandos de solo lectura

```powershell
az account show
az group list --output table
az sql server show --name sql-fastandfurious-dev --resource-group rg-sql-dev-eastus
az containerapp list --resource-group rg-faf-demo --output table
```

No ejecute `az sql server firewall-rule create` ni cambie `publicNetworkAccess` desde la revisión.

## 8. Hechos no verificados en esta pasada

- Contenido interno de las imágenes worker (si consumen Service Bus de verdad).
- Si `auth-logs` o `pdfs` tienen blobs escritos por el runtime actual.
- Private endpoints de SQL (no se re-listaron).
- Valor actual de `use_placeholder_images` en el tfvars de apply (las imágenes vivas ya son ACR).
- Suscripción distinta de la sesión CLI actual.
