# ADR-014 — Health checks y sondeo del SPA

- **Estado:** Aceptado
- **Fecha:** 27 dic 2026
- **Fuente:** HT-08, README, `HealthEndpoints`. Pedido explícito de revisión.

## Contexto

Compose y Container Apps necesitan saber si la API puede recibir tráfico. El operador necesita ver si el backend o SQL cayeron. Liveness no debe depender de SQL; readiness sí, y además de migrate/seed.

## Decisión

Tres endpoints anónimos con Response Pattern:

| Ruta | Semántica |
| --- | --- |
| `GET /health/live` | Proceso arriba (`self`). No consulta SQL. |
| `GET /health/ready` | Tags Ready: `database` + `startup`, y `IReadinessState`. 200 solo tras migrate/seed/verify. |
| `GET /health` | Agregado; 503 si algún check Unhealthy. |

Checks oficiales: `AddHealthChecks`, `AddDbContextCheck<FastAndFuriousDbContext>`, `StartupReadinessHealthCheck`.

Compose: healthcheck API = `/health/ready`. Azure: probes startup y readiness al mismo path.

SPA: lee `config.json`, sondea al inicio y cada `healthcheckIntervalMinutes` (default 5). Env Compose: `HEALTHCHECK_INTERVAL_MINUTES`. Azure SPA no inyecta la env; el script usa 5.

## Alternativas rechazadas

- **Un solo `/health`:** liveness y readiness se mezclan; un SQL caído reiniciaría el proceso en bucle.
- **Readiness sin verificar seed:** el evaluador podría entrar sin ciudades ni usuario.
- **Health autenticado:** las probes de plataforma no llevan JWT.
- **Sondeo SPA fijo en código sin config runtime:** Compose no podría cambiar el intervalo sin rebuild. El default 5 cubre ausencia de variable.

## Consecuencias

- Un orquestador que solo mire `/health/live` puede enviar tráfico antes de ready. Las probes Azure usan ready.
- Si migrate falla, el initializer relanza: el proceso puede caer.
- El SPA muestra **Backend activo** o una pantalla de indisponibilidad en español.

## Evidencia

- `Api/Health/HealthEndpoints.cs`
- `Program.cs` registro de checks
- `docker-compose.yml` healthcheck
- `frontend/src/app/core/health/`
- Verificación Azure 27-dic-2026: live/ready/health 200

## Cómo desafiar

Parar SQL: `/health/live` sigue 200; `/health/ready` pasa a 503. Arrancar de nuevo: ready 200 tras seed.
