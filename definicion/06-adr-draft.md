# 06 — Decisiones arquitectónicas (ADR)

**Estado global:** aceptados tras cerrar `05-preguntas-clarificacion.md`.  
**Formato:** ID, Estado, Contexto, Decisión, Consecuencias.

---

## ADR-001 — Arquitectura hexagonal
- **Estado:** Aceptado
- **Decisión:** dominio / aplicación / infraestructura / API. Dominio sin EF, JWT ni ASP.NET.
- **Consecuencias:** tests de liquidación sin BD. `DbContext` no entra a un caso de uso.

## ADR-002 — Persistencia
- **Estado:** Aceptado
- **Decisión:** solo EF Core (P-04 A) + SQL Server (P-05 B) + Azure SQL (T-02 B) + Ardalis Specification 10.0.0.
- **Consecuencias:** un `DbContext`; migraciones; README con cadena SQL Server. Dapper no se usa.

## ADR-003 — Parámetros y seeding
- **Estado:** Aceptado
- **Decisión:** tablas de parámetros + seeder solo-inserción + `GET` autenticado (P-14 A).
- **Consecuencias:** el evaluador cambia BD y el seeder no pisa valores.

## ADR-004 — Consecutivo
- **Estado:** Aceptado
- **Decisión:** `SEQUENCE` SQL Server dentro de la transacción de venta. Solo si la venta persiste (P-30 A).
- **Consecuencias:** índice único en `RemittanceNumber`. Un rechazo no consume número.

## ADR-005 — JWT, hash y refresh
- **Estado:** Aceptado
- **Decisión:** HMAC-SHA256; access 15 min en memoria; refresh 8 h en cookie HttpOnly, un solo uso, familia revocable; hash `PasswordHasher<T>`; Cognito fuera (P-32 A).
- **Consecuencias:** CORS con credentials si hay cookie. 401 no se reintenta. README publica usuario/clave, nunca el secreto de firma.

## ADR-006 — Cotización
- **Estado:** Aceptado
- **Decisión:** `POST /cotizaciones` de solo lectura (P-15 B). El POST de venta recalcula.
- **Consecuencias:** una sola fórmula en dominio. Signals guardan inputs y el último resultado.

## ADR-007 — Impresión
- **Estado:** Aceptado
- **Decisión:** HTML + `window.print` (P-26 A). Factura = número de remesa (P-27 A). PDF solo en saga Azure / diseño AWS.
- **Consecuencias:** sin QuestPDF. Reimpresión lee la venta persistida.

## ADR-008 — Sin MediatR comercial
- **Estado:** Aceptado
- **Decisión:** `IUseCase<TRequest,TResponse>` + DI nativo. El mapeo de DTOs usa Mapster (ADR-020).
- **Consecuencias:** veto a MediatR ≥ 13 y AutoMapper.

## ADR-009 — Docker y Desktop First
- **Estado:** Aceptado
- **Decisión:** Compose API+SPA+SQL Server + README local (P-07 A, P-33 A). Desktop First RT-06 (P-08 A). Dockerfiles independientes + Compose (T-16 B).
- **Consecuencias:** nginx para el SPA; env en Compose; layout de dos columnas desde 1280 px.

## ADR-010 — Pruebas y 90%
- **Estado:** Aceptado
- **Decisión:** NUnit + Coverlet 90% + runner oficial Angular (P-06 A, P-33 A). `Assert.That`.
- **Consecuencias:** CI/Docker falla bajo 90%. 3 ejemplos y 3 rechazos al 100%. Plan en `10`.

## ADR-011 — AWS
- **Estado:** Aceptado
- **Decisión:** ECS Fargate + SQS/DLQ + RDS PostgreSQL Multi-AZ. JWT propio.
- **Consecuencias:** POST persiste y encola. Idempotencia por remesa. ADR corto en `07`.

## ADR-012 — SDLC
- **Estado:** Aceptado
- **Decisión:** trunk-based corto + PR + pipelines DEV/QA/PROD (diseño). Runtime Terraform: un ambiente demo (T-08 A).
- **Consecuencias:** `main` protegida; CI con cobertura 90%.

## ADR-013 — Runtime Azure
- **Estado:** Aceptado
- **Decisión:** Container Apps + ACR + Azure SQL + Service Bus topics + Blob + Insights. Coreografía. Root Terraform. Estado local. No aplicar en esta fase.
- **Consecuencias:** workers PDF, DIAN stub, notificación stub y auditoría. Secretos del container + env. Red pública + TLS + firewall SQL.

## ADR-014 — Logs Blob
- **Estado:** Aceptado
- **Decisión:** JSON Lines diarios, 90 días, mismo Storage Account que PDFs (T-18 B).
- **Consecuencias:** `IAuthAuditLog`. Bloqueo no vive en el `.txt`.

## ADR-015 — Bloqueo
- **Estado:** Aceptado
- **Decisión:** 5 fallos / 15 min; columnas en usuarios; expira a 15 min; 403 `USER_BLOCKED`; `/usuario-bloqueado`.
- **Consecuencias:** guard e interceptor globales.

## ADR-016 — Volumen
- **Estado:** Aceptado
- **Decisión:** 3 decimales; volumen exacto; `≤ 1.2` válido.

## ADR-017 — Response Pattern
- **Estado:** Aceptado
- **Decisión:** wrapper con `succeeded` y `httpCode`. Sin ProblemDetails al cliente.

## ADR-018 — Swagger
- **Estado:** Aceptado
- **Decisión:** todos los ambientes; `SWAGGER_ENABLED`; default `false`; cada endpoint documentado.

## ADR-019 — Diagramas ER y saga
- **Estado:** Aceptado
- **Contexto:** el usuario pidió diagrama entidad-relación y diagrama de la saga, ambos en Mermaid.
- **Decisión:** ambos viven en `03-arquitectura-c4.md` (`erDiagram` y `flowchart`).
- **Consecuencias:** el ER no incluye tabla de logs. La saga Azure es coreografía Service Bus; la del Anexo 2 usa SQS.

## ADR-020 — Mapeo de DTOs con Mapster
- **Estado:** Aceptado
- **Contexto:** AutoMapper ≥ 15 es comercial o RPL-1.5. El usuario pidió Mapster en lugar de mapeo manual.
- **Decisión:** Mapster **10.0.16** + `Mapster.DependencyInjection` 10.0.16. Licencia MIT. Compatible con .NET 10.
- **Consecuencias:** Domain no referencia Mapster. Los perfiles/`TypeAdapterConfig` viven en Application o Api. AutoMapper no se instala. Antes de implementar se relee la licencia de la versión exacta.

---

## Tablero

| ADR | Título | Estado |
| --- | --- | --- |
| ADR-001 a ADR-020 | Ver secciones | Aceptado |
