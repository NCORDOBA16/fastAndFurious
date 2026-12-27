# Paquete de revisión — FastAndFurious

Punto de entrada para un líder técnico que debe **entender, ejecutar, desafiar y puntuar** la solución. El resto de este paquete está escrito contra el código y contra Azure verificado el 27 de diciembre de 2026. Si un hecho no se pudo comprobar, se marca como tal.

Este directorio **no sustituye** `definicion/` (fuente de verdad de requisitos) ni las guías operativas de `guides/`. Las enlaza y las pone en orden de revisión.

## Empiece aquí

1. Lea este índice (5 min).
2. Siga el [plan de 30 / 60 / 90 minutos](#plan-de-revision-30--60--90-minutos).
3. Use el [checklist](checklist-revision.md) para puntuar.
4. Contraste cada hallazgo con [limitaciones y riesgos](limitaciones-y-riesgos.md). Un revisor de élite debe encontrar esas debilidades documentadas, no escondidas.

Credenciales de aplicación sembradas (no son el login de Azure SQL):

| Campo | Valor | Dónde está en código |
| --- | --- | --- |
| Usuario | `operador` | `SeedCatalog.DefaultUserName`; override `SEED_USERNAME` |
| Contraseña | `Operador.2026!` | `SeedCatalog.DefaultPassword`; override `SEED_PASSWORD` |

La contraseña de `adminDB` de Azure SQL **no** está en el repositorio.

## Mapa del paquete

| Documento | Para qué sirve en la revisión |
| --- | --- |
| [variables-y-secretos.md](variables-y-secretos.md) | Catálogo completo: nombre, propósito, obligatorio, local / Docker / Azure, placeholders. |
| [inventario-recursos.md](inventario-recursos.md) | Qué existe, nombres, URLs, qué creó Terraform y qué se reutilizó. |
| [diagramas.md](diagramas.md) | Mermaid alineado al código: contexto, contenedores, hexagonal, JWT, despliegue, ER, saga real vs declarada. |
| [adr/README.md](adr/README.md) | ADR de las decisiones cerradas, con alternativas rechazadas. |
| [como-ejecutar-y-verificar.md](como-ejecutar-y-verificar.md) | Arranque, tests, cobertura, Swagger, health, seed. |
| [trazabilidad.md](trazabilidad.md) | RF / HU / HT → código → tests → cómo verificar el criterio. |
| [checklist-revision.md](checklist-revision.md) | Lista de revisión: arquitectura, seguridad, tests, IaC, limitaciones. |
| [limitaciones-y-riesgos.md](limitaciones-y-riesgos.md) | Brechas honestas y riesgo residual. |

## Documentación previa (extender, no duplicar)

| Ruta | Rol |
| --- | --- |
| [`README.md`](../README.md) | Arranque rápido, cadena AES, contrato HTTP, saga local. |
| [`AGENT.md`](../AGENT.md) | Reglas de sesión y Conventional Commits. |
| [`definicion/`](../definicion/) | Requisitos formalizados, C4, ADR cortos ADR-001–020, HU, HT, plan de pruebas. |
| [`guides/`](../guides/README.md) | Despliegue local, Azure SQL reutilizada, Terraform. |
| [`terraform/README.md`](../terraform/README.md) | Root module. |
| [`arquitectura-aws-devops/`](../arquitectura-aws-devops/README.md) | Anexo 2: diseño AWS y SDLC. No es el runtime. |
| [`.env.example`](../.env.example) | Plantilla local. Contiene valores de **demo**; no los copie a tickets. |
| [`docker-compose.yml`](../docker-compose.yml) | SQL Server + API + SPA. |

Los ADR cortos de `definicion/06-adr-draft.md` siguen siendo la decisión de formalización. Los de [`docs/adr/`](adr/README.md) son la versión de revisión: contexto, alternativas y evidencia de código.

## Qué es la solución, en una página

Admisión logística: login JWT, captura de envío, liquidación parametrizada, remesa, impresión HTML y reporte.

| Capa | Realidad del código |
| --- | --- |
| Backend | .NET 10 hexagonal: `Domain` (sin paquetes), `Application` (`IUseCase`, Mapster, FluentValidation), `Infrastructure` (EF Core SQL Server, Ardalis 10.0.0), `Api` (Minimal APIs). |
| Frontend | Angular 22 Standalone + Signals. Access token en memoria. Refresh en cookie HttpOnly. |
| Persistencia | SQL Server. Code First (`Database.Migrate()`, nunca `EnsureCreated`). Seed **solo inserción**. `SEQUENCE dbo.RemesaSeq` desde 1000001. |
| Contrato | `{ errors, message, data, succeeded, httpCode }`. 400 contrato, 422 tope, 401, 403 `USER_BLOCKED`, 404. |
| Local | Compose: `fastandfurious-sqlserver`, `fastandfurious-api` (`:5080`), `fastandfurious-spa` (`:4200`). nginx del SPA reenvía `/api`. |
| Azure (verificado) | SPA y API en Container Apps con FQDN distintos. Cookie `SameSite=None; Secure`. SQL existente reutilizada. |
| Saga | **Local:** adaptador de archivos dentro del proceso API. **Azure:** Terraform creó Service Bus, Blob y 4 workers; **el código de la API no lee** `SERVICEBUS_*` ni Storage. Sigue el adaptador local. |

## URLs

| Pieza | Local | Azure (verificado) |
| --- | --- | --- |
| SPA | http://localhost:4200 | https://ca-faf-demo-spa.icypond-15519cda.eastus.azurecontainerapps.io |
| API | http://localhost:5080 | https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io |
| Swagger | http://localhost:5080/swagger (`SWAGGER_ENABLED=true`) | https://ca-faf-demo-api.icypond-15519cda.eastus.azurecontainerapps.io/swagger |
| Liveness | `GET /health/live` | mismo path en el FQDN de la API; respondió 200 |
| Readiness | `GET /health/ready` | respondió 200 (`data.status = ready`) |
| Salud agregada | `GET /health` | respondió 200; `database` y `startup` Healthy |

JWT: issuer `FastAndFurious`, audience `FastAndFurious.Spa`. Access 15 min. Refresh 8 h.

## Plan de revisión 30 / 60 / 90 minutos

### 30 minutos — ¿corre y el dominio liquida bien?

1. Lea [limitaciones-y-riesgos.md](limitaciones-y-riesgos.md) secciones 1–3 (5 min). Evita puntuar la saga Azure como si el código la ejecutara.
2. Abra el SPA Azure o levante Compose ([como-ejecutar-y-verificar.md](como-ejecutar-y-verificar.md)).
3. `GET /health/ready` → 200.
4. Login `operador` / `Operador.2026!`.
5. Cotice el ejemplo oficial: 4 kg, valor 80.000, 0.4 × 0.3 × 0.2 → total **54.085,50**.
6. Confirme venta: remesa `>= 1000001`.
7. `dotnet test FastAndFurious.slnx --filter Category=Oficial` desde `backend/` (SQL Server en `127.0.0.1,1433`).

Criterio de salida: el evaluador vio login, liquidación oficial, remesa y health. Sabe que la saga Azure del diagrama C4 **no** es el runtime del código.

### 60 minutos — arquitectura, seguridad, persistencia

Además de los 30:

1. Recorra [diagramas.md](diagramas.md): hexagonal, JWT+refresh, ER real.
2. Abra `SettlementService`, `RegistrarVentaUseCase`, `LoginUseCase`, `RefreshUseCase`, `AesGcmConnectionStringProtector`.
3. Compruebe que Domain no referencia EF, JWT ni Mapster (`FastAndFurious.Domain.csproj` no tiene `PackageReference`).
4. Cadena SQL: la API solo acepta `CONNECTIONSTRING_CIPHERTEXT` + `CONNECTIONSTRING_AES_KEY`.
5. Seed insert-only: cambie `IvaTasa` en SQL, reinicie, `GET /api/parametros` conserva el valor.
6. Lea ADR-005, ADR-021, ADR-013 y ADR-026 (brecha saga/Blob).
7. Terraform: `data.azurerm_mssql_*` reutiliza SQL; no hay `azurerm_mssql_server`.

Criterio de salida: puede explicar por qué hay cookie `None` en Azure, por qué el consecutivo no se consume en un 422, y qué secretos nunca deben estar en claro.

### 90 minutos — trazabilidad, IaC, puntuación

Además de los 60:

1. Recorra [trazabilidad.md](trazabilidad.md) RF-01 a RF-19 y marque evidencia.
2. Ejecute cobertura backend (`scripts/check-backend-coverage.ps1`) y `npx ng test --no-watch --coverage`. Umbral 90 % líneas y ramas.
3. Revise tests `Category=Oficial` frente a la tabla de `definicion/10-plan-pruebas-cobertura.md`. Note que hay fixtures `Coverage*` cuyo propósito es cubrir ramas.
4. Inventario Azure ([inventario-recursos.md](inventario-recursos.md)): ACR, 6 Container Apps, Service Bus, Storage, Insights. SQL en **centralus**; el resto en **eastus**.
5. Confirme workers: imágenes `worker-*:demo` en ACR, **sin Dockerfile de workers en este repo**.
6. Anexo 2: `arquitectura-aws-devops/` es diseño, no runtime.
7. Cierre con [checklist-revision.md](checklist-revision.md).

Criterio de salida: puntuación defendible, con gaps nombrados (Service Bus no cableado, logs en disco del contenedor, secretos de demo en `.env.example` y `launchSettings.json`, sin pipeline CI en el repo).

## Cómo desafiar la solución (preguntas de élite)

- ¿El POST de venta confía en totales del cliente? Debe recalcular en `SettlementService`.
- ¿Un 422 de volumen consume `RemesaSeq`? El `NEXT VALUE FOR` ocurre dentro de la transacción, después de liquidar.
- ¿El seeder pisa `IvaTasa`? `DataSeeder` retorna si la clave existe.
- ¿Hay fallback a cadena SQL en claro? `DecryptFromEnvironment` falla si falta ciphertext o clave.
- ¿Swagger se enciende solo? Default `false` si `SWAGGER_ENABLED` no es exactamente `true`.
- ¿Los workers de Azure consumen `venta-registrada`? El publicador registrado es `LocalEventPublisher`.
- ¿Los logs de auth llegan a Blob? `AuthAuditLog` escribe stdout y `auth-logs/yyyy-MM-dd.txt` junto al binario.
- ¿Terraform crea otra Azure SQL? El state y el código usan data sources.

## Qué no hacer durante la revisión

- No ejecute `terraform apply` ni `destroy` salvo autorización explícita.
- No imprima `terraform output -raw sql_connection_string`, ni valores de secretos de Container Apps.
- No commitee `.env`, `terraform.tfvars` ni `terraform.tfstate`.
- No use la contraseña de `sa` de Docker contra Azure SQL.
