# Guías — FastAndFurious

Índice para el evaluador. Siga el documento que corresponda al entorno.

Revisión de líder técnico (arquitectura, secretos, inventario, ADR, checklist): [`docs/README.md`](../docs/README.md).

| Guía | Cuándo usarla |
| --- | --- |
| [`despliegue.md`](despliegue.md) | Arranque local con Docker Compose o en el host. SQL Server de Compose, pruebas y lista de humo. |
| [`azure-sql.md`](azure-sql.md) | Reutilizar la Azure SQL **ya creada** (`FastAndFurious` en `sql-fastandfurious-dev`). Cifrado AES-256-GCM, variables y bloqueo de red. |
| [`terraform.md`](terraform.md) | Revisar el IaC (`fmt` / `validate`). El módulo **crearía** otra SQL en otro resource group. **No aplicar** en esta fase. |

La API nunca recibe la cadena SQL en claro. Descifra `CONNECTIONSTRING_CIPHERTEXT` con `CONNECTIONSTRING_AES_KEY`. No commitee `.env`, `terraform.tfvars` ni la contraseña de Azure SQL.
