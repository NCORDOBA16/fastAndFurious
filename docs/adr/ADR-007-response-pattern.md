# ADR-007 — Response Pattern

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-017, P-39 A, RT-04, RT-W

## Contexto

Swagger, Angular e evaluador necesitan un solo contrato de éxito y error. ProblemDetails de ASP.NET no es el contrato pedido.

## Decisión

Toda respuesta JSON de negocio y health:

```json
{ "errors": [], "message": "OK", "data": {}, "succeeded": true, "httpCode": 200 }
```

- 400 contrato (`ContractValidationException`)
- 422 tope (`BusinessRuleException`)
- 401 / 403 `USER_BLOCKED`
- 404
- 201 en venta (`Results.Json` con status 201)

`ApiExceptionHandler` traduce excepciones al wrapper. JWT challenge/forbidden también escriben el wrapper. El SPA hace unwrap y trabaja con `data`.

## Alternativas rechazadas

- **ProblemDetails / RFC 7807 como contrato público:** P-39 A lo excluye.
- **HTTP 200 con succeeded false para todo:** pierde semántica de 401/422.
- **Errores distintos por endpoint:** el interceptor no podría ser global.

## Consecuencias

- El status HTTP y `httpCode` deben coincidir; los tests lo afirman.
- `AddProblemDetails()` sigue registrado: riesgo menor si un middleware responde antes del handler.
- Health usa el mismo wrapper (`HealthResponseWriter`).

## Evidencia

- `Application/Contracts/ApiResponse.cs`
- `Api/Middleware/ApiExceptionHandler.cs`
- `Api/Middleware/ResponsePatternResults.cs`
- `frontend/.../unwrap-interceptor.ts`

## Cómo desafiar

`GET /api/ciudades` sin token: 401 y body con `succeeded: false`, `httpCode: 401`.
