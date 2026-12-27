# ADR-008 — Mapster 10.0.16

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-020, RT-MAP, gobernanza de librerías

## Contexto

Hace falta mapear DTOs. AutoMapper ≥ 15 es comercial o RPL-1.5. Mapeo manual era aceptable, pero se pidió Mapster.

## Decisión

Mapster **10.0.16** + `Mapster.DependencyInjection` **10.0.16** (MIT). Registro en Application (`MappingConfig`). Domain no referencia Mapster.

## Alternativas rechazadas

- **AutoMapper cualquier versión reciente:** veto de licencia / gobernanza.
- **Mapeo manual en cada caso de uso:** válido, pero se cerró Mapster.
- **Mapster en Domain:** rompería el hexágono.

## Consecuencias

- Subir de versión exige releer licencia.
- Perfiles viven fuera de Domain.

## Evidencia

- `FastAndFurious.Application.csproj`
- `Application/Mapping/MappingConfig.cs`
- Domain `.csproj` sin PackageReference

## Cómo desafiar

`dotnet list package` en Domain: vacío. En Application: Mapster 10.0.16.
