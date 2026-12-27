# ADR-001 — Arquitectura hexagonal .NET 10

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-001 / ADR-008 de formalización, RT-01, HT-01

## Contexto

La liquidación (peso, rangos, IVA, topes) debe poder probarse sin SQL ni HTTP. El perfil pide hexagonal. MediatR ≥ 13 y AutoMapper ≥ 15 están vetados por licencia.

## Decisión

Cuatro proyectos:

- `FastAndFurious.Domain`: entidades, VOs, `SettlementService`. Cero paquetes NuGet.
- `FastAndFurious.Application`: `IUseCase<TRequest,TResponse>`, puertos, FluentValidation, Mapster.
- `FastAndFurious.Infrastructure`: EF, JWT, seed, AES, saga local, logs.
- `FastAndFurious.Api`: Minimal APIs, JWT Bearer, health, Swagger, composition root.

DI nativo. Sin MediatR. Casos de uso explícitos registrados en `Application/DependencyInjection.cs`.

## Alternativas rechazadas

- **CRUD en controllers + DbContext:** acopla HTTP a persistencia; tests de liquidación exigirían BD.
- **MediatR:** licencia y ceremonia innecesaria para ~10 casos de uso.
- **Clean Architecture con más capas (presenters, etc.):** costo sin beneficio en esta prueba.
- **Monolito de un solo proyecto:** no demuestra el corte hexagonal pedido.

## Consecuencias

- `DbContext` no entra a un caso de uso; entra a repositorios.
- El composition root conoce Infrastructure (pragmático en ASP.NET).
- Sustituir SQL o el bus implica otro adaptador, no tocar `SettlementService`.
- Hoy el puerto `IEventPublisher` tiene un solo adaptador: local.

## Evidencia

- `backend/src/FastAndFurious.Domain/FastAndFurious.Domain.csproj`
- `backend/src/FastAndFurious.Application/Abstractions/IUseCase.cs`
- `backend/src/FastAndFurious.Api/Program.cs`

## Cómo desafiar

Buscar `using Microsoft.EntityFrameworkCore` o `Mapster` bajo `Domain/`. No debe haber.
