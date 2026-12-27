# ADR-002 — SQL Server + EF Core Code First

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** P-04 A, P-05 B, T-02 B, ADR-002, HT-02

## Contexto

El enunciado admite persistencia relacional. La ronda cerró SQL Server local y Azure SQL en runtime. Un solo ORM.

## Decisión

- Motor: SQL Server 2022 en Docker; Azure SQL Database `FastAndFurious` en runtime Azure.
- ORM único: EF Core 10.0.16 + provider SqlServer.
- Esquema: migraciones Code First. Arranque: `Database.MigrateAsync()`. Prohibido `EnsureCreated`.
- Un `FastAndFuriousDbContext`.
- Dapper no se usa.

## Alternativas rechazadas

- **PostgreSQL / Npgsql:** cerrado en P-05 B. El Anexo 2 sí diseña RDS PostgreSQL; no es este runtime.
- **EnsureCreated:** no versiona; el evaluador no puede ver migraciones.
- **Database-first / scripts sueltos:** contradice Code First pedido en implementación.
- **Dos ORM (EF + Dapper):** P-04 A.

## Consecuencias

- La API espera SQL, migra, siembra y verifica antes de readiness.
- Azure SQL exige `Encrypt=True` en la cadena (cifrada).
- El SKU Basic y la región centralus de la base existente no los elige el código EF.
- Tests de API dependen de SQL Server real en `127.0.0.1,1433`.

## Evidencia

- `FastAndFurious.Infrastructure.csproj` (EF SqlServer)
- `DatabaseInitializer.InitializeAsync`
- `Persistence/Migrations/20261227005425_InitialCreate.cs`
- Búsqueda `EnsureCreated`: sin coincidencias en `backend/src`

## Cómo desafiar

Arrancar sin SQL: readiness no llega a 200. Buscar `EnsureCreated` en el repo.
