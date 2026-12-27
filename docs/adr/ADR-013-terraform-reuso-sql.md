# ADR-013 — Terraform Azure y reuso de la SQL existente

- **Estado:** Aceptado (runtime). La formalización T-11 “no aplicar” quedó superada por el despliegue demo.
- **Fecha:** 27 dic 2026
- **Fuente:** ADR-013, T-01–T-18, HT-10. Inventario verificado 27-dic-2026.

## Contexto

Ya existía Azure SQL `FastAndFurious` en `sql-fastandfurious-dev` (`rg-sql-dev-eastus`, región real **centralus**, login `adminDB`). Crear otra base duplicaría datos y contradiría la guía de reuso. El runtime pedido es Container Apps + ACR + Service Bus + Blob + Insights.

## Decisión

- Un root module, estado **local**, un ambiente `demo`.
- SQL: **data sources**. No `azurerm_mssql_server` ni database administrados. No se toca firewall ni SKU.
- Crea `rg-faf-demo` y el resto del runtime en **eastus**.
- Secretos: secretos de Container App + env. Sin Key Vault.
- Imágenes: placeholder o ACR según `use_placeholder_images`. El demo vivo corre `api:demo` y `spa:demo` desde `acrfafdemoja4dop2c.azurecr.io`.
- API Azure: `COOKIE_SAMESITE=None`, CORS al FQDN del SPA, `API_BASE_URL` en el SPA.

Esta revisión **no** aplica Terraform.

## Alternativas rechazadas

- **Crear una segunda Azure SQL en eastus:** más simple de red; duplica el servidor ya pagado/creado.
- **Estado remoto (azurerm backend):** T-07 cerró estado local.
- **Key Vault + Managed Identity para secretos de app:** T-09 B. La identidad sí existe para `AcrPull`.
- **Módulos AVM:** el runtime cerrado es un root module de demo, no un módulo certificado.
- **No desplegar nada:** T-11; el ambiente demo actual sí está aplicado. Se documenta el hecho.

## Consecuencias

- Compute y datos en regiones distintas.
- SQL pública + `AllowAllWindowsAzureIps` para que Container Apps lleguen.
- `terraform destroy` del state no debe borrar la SQL (no está en managed resources).
- El código de la API **aún no** usa Service Bus/Blob/Insights que Terraform crea (ADR-016).
- `.tfstate` local contiene secretos; gitignored.

## Evidencia

- `terraform/sql.tf` (solo data)
- `terraform/container_apps.tf`
- State: outputs `sql_server_fqdn`, `api_fqdn`, `spa_fqdn`
- CLI: RG `rg-faf-demo` y `rg-sql-dev-eastus`

## Cómo desafiar

En `terraform/`, buscar `resource "azurerm_mssql`. No debe haber. `az sql db show` sobre la base existente. No ejecutar apply.
