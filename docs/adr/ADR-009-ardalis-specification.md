# ADR-009 — Ardalis.Specification 10.0.0

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-002, RT-S, HT-02

## Contexto

El grid de ventas necesita filtro, orden, paginación e includes. Specification evita queries ad hoc dispersas. Ardalis 15.x cambió de licencia.

## Decisión

`Ardalis.Specification` **10.0.0** y `Ardalis.Specification.EntityFrameworkCore` **10.0.0** (última línea MIT). Specs en `Persistence/Specifications/VentaSpecs.cs`: por id, reporte paginado, conteo.

No subir a 15.x sin revisar licencia.

## Alternativas rechazadas

- **IQueryable expuesto al caso de uso:** filtra persistencia hacia Application.
- **Ardalis 15:** riesgo de licencia comercial/community.
- **Solo LINQ en el repositorio sin specification:** aceptable, pero la ronda cerró Ardalis.

## Consecuencias

- El evaluador de EF vive en Infrastructure.
- Paginación: `Skip/Take` en la spec de reporte.

## Evidencia

- `FastAndFurious.Infrastructure.csproj`
- `VentaSpecs.cs`
- `VentaRepository`

## Cómo desafiar

Confirmar versión 10.0.0 en el csproj. `GET /api/ventas?page=1&pageSize=10&remesa=1000001`.
