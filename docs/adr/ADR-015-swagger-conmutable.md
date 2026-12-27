# ADR-015 — Swagger conmutable por entorno

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-018, P-20, RT-SW, HT-04

## Contexto

El evaluador necesita Swagger. En un ambiente real puede querer apagarlo. Default seguro: apagado.

## Decisión

`SWAGGER_ENABLED=true` (ignore case) enciende UI y `swagger.json`. Si la variable no existe, **false**. Compose exige el valor. Demo local y Azure demo: `true` (verificado en la API Azure).

Cada endpoint declara summary, description, códigos y schema del Response Pattern. Auth Bearer en Swagger.

## Alternativas rechazadas

- **Swagger siempre on:** contradice P-20.
- **Swagger solo en Development:** el enunciado/ronda piden todos los ambientes, conmutado por env. Azure corre `Production` con Swagger on a propósito para la demo.
- **OpenAPI sin UI:** el evaluador pide poder probar.

## Consecuencias

- Olvidar la variable apaga Swagger; no es un fallo de arranque.
- La UI queda pública si el flag está on: aceptable en demo; riesgo si el FQDN es público (lo es).

## Evidencia

- `RequiredEnvironment.IsSwaggerEnabled`
- `Program.cs`
- `ApiEndpoints` metadatos OpenAPI
- Test `Swagger_WhenEnabled_IsReachable`

## Cómo desafiar

Arrancar con `SWAGGER_ENABLED=false`: `/swagger` no debe servir la UI. Con `true`, login y Authorize Bearer.
