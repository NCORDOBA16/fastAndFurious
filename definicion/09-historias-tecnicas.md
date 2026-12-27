# 09 — Historias Técnicas

**Estado:** Definitivas.  
**Trazabilidad:** RT/RNF de `02`, C4 de `03`, ADR de `06`.

---

## HT-01 — Backend hexagonal .NET 10
Proyectos Domain, Application, Infrastructure, Api. Casos de uso `IUseCase`. Sin MediatR comercial. Mapeo de DTOs con Mapster; Domain no referencia Mapster.  
**Traza:** RT-01, ADR-001, ADR-008, ADR-020.

## HT-02 — Persistencia SQL Server + EF Core + Specification
Migraciones, seeding idempotente, Ardalis 10.0.0, SEQUENCE de remesa. Diagrama ER en `03`.  
**Traza:** RT-02, RT-09, ADR-002, ADR-003, ADR-004, ADR-019.

## HT-03 — Seguridad JWT, hash y refresh
HMAC-SHA256, PasswordHasher, cookie refresh, revocación de familia, bloqueo en usuarios.  
**Traza:** RT-03, ADR-005, ADR-015.

## HT-04 — Response Pattern, middleware y Swagger
Wrapper en todas las respuestas. `IExceptionHandler` logea Blob + stdout. Cada endpoint documentado. `SWAGGER_ENABLED` default false.  
**Traza:** RT-04, ADR-017, ADR-018.

## HT-05 — Angular 22+ Desktop First
Standalone, Signals, unwrap, preserve query params, guards, interceptor, impresión HTML, UI español, fechas Bogota.  
**Traza:** RT-05, RT-06, ADR-009.

## HT-06 — Polly y variables obligatorias
Login, logout, refresh. `AUTH_RETRY_MAX_ATTEMPTS` y `AUTH_RETRY_BASE_DELAY_MS`. Sin default silencioso.  
**Traza:** RF-01, RT-07, P-33c.

## HT-07 — Logs de autenticación en Blob
JSON Lines diario, 90 días, mismo Storage Account que PDFs.  
**Traza:** RF-17, ADR-014, T-18 B.

## HT-08 — Docker
Dockerfile API, Dockerfile SPA, Compose con SQL Server, healthchecks, README local y Compose.  
**Traza:** RT-08, ADR-009.

## HT-09 — Saga de demostración
Coreografía Service Bus. Diagrama en `03`. Workers PDF, DIAN stub, notificación stub, auditoría. Idempotencia y DLQ.  
**Traza:** RF-19, RT-09, ADR-013, ADR-019.

## HT-10 — Terraform Azure
Root module: RG, ACR, Container Apps, Azure SQL, Service Bus, Blob, Insights, secretos, lifecycle. Estado local. No aplicar en esta fase.  
**Traza:** T-01 a T-18, ADR-013.

## HT-11 — Calidad 90%
NUnit + `Assert.That`, Coverlet, tests Angular del CLI. Pipeline/Docker falla bajo 90%.  
**Traza:** RT-07, RNF-06, ADR-010, `10`.

## HT-12 — Anexo 2
Carpeta `/arquitectura-aws-devops`: diagrama AWS, ADR-011 corto, SDLC.  
**Traza:** F3, P-03 A, T-14 C, `07`.

## HT-13 — Gobierno de librerías
Inventario `04`. Pin Ardalis 10.0.0 y Mapster 10.0.16. Veto MediatR 13+, AutoMapper, FluentAssertions 8+, QuestPDF, MassTransit comercial.  
**Traza:** RNF-04, ADR-008, ADR-020.
