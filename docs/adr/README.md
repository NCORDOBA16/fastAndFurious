# ADR de revisión — FastAndFurious

Decisiones cerradas para el líder técnico. Complementan los ADR cortos de [`definicion/06-adr-draft.md`](../../definicion/06-adr-draft.md). No reabren la ronda de [`definicion/05`](../../definicion/05-preguntas-clarificacion.md).

Plantilla común: estado, contexto, decisión, alternativas rechazadas, consecuencias, evidencia, cómo desafiar.

| ADR | Título | Formalización |
| --- | --- | --- |
| [ADR-001](ADR-001-arquitectura-hexagonal.md) | Arquitectura hexagonal .NET 10 | ADR-001, ADR-008 |
| [ADR-002](ADR-002-sql-server-ef-code-first.md) | SQL Server + EF Core Code First | ADR-002 |
| [ADR-003](ADR-003-seed-insert-only.md) | Seed solo inserción | ADR-003 |
| [ADR-004](ADR-004-secuencia-remesa.md) | `SEQUENCE` de remesa | ADR-004 |
| [ADR-005](ADR-005-jwt-hmac-refresh-cookie.md) | JWT HMAC + refresh cookie | ADR-005, ADR-015 |
| [ADR-006](ADR-006-angular-standalone-signals.md) | Angular Standalone + Signals | ADR-009, RT-05 |
| [ADR-007](ADR-007-response-pattern.md) | Response Pattern | ADR-017 |
| [ADR-008](ADR-008-mapster.md) | Mapster 10.0.16 | ADR-020 |
| [ADR-009](ADR-009-ardalis-specification.md) | Ardalis.Specification 10.0.0 | ADR-002, RT-S |
| [ADR-010](ADR-010-nunit-cobertura.md) | NUnit + 90 % | ADR-010 |
| [ADR-011](ADR-011-docker-compose.md) | Docker Compose y contenedores separados | ADR-009, T-16 B |
| [ADR-012](ADR-012-aes-256-gcm-cadena.md) | AES-256-GCM de la cadena SQL | runtime / RNF-02 |
| [ADR-013](ADR-013-terraform-reuso-sql.md) | Terraform y reuso de SQL existente | ADR-013, T-11 |
| [ADR-014](ADR-014-health-checks.md) | Liveness, readiness y sondeo SPA | HT-08, health |
| [ADR-015](ADR-015-swagger-conmutable.md) | Swagger por `SWAGGER_ENABLED` | ADR-018 |
| [ADR-016](ADR-016-saga-local-vs-azure.md) | Saga local frente a infra Azure | ADR-013, RF-19 |

Los números de esta carpeta **no** coinciden uno a uno con `definicion/06` (allí ADR-009 es Docker; aquí ADR-009 es Ardalis). Use el título. La tabla de arriba mapea a la formalización.
