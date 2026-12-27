# ADR-011 — Docker Compose y contenedores SPA/API separados

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-009, P-07 A, T-16 B, HT-08, RT-08

## Contexto

El evaluador debe levantar API, SPA y SQL sin instalar el stack completo. En Azure, SPA y API son Container Apps distintas.

## Decisión

- Un Dockerfile por app: `backend/src/FastAndFurious.Api/Dockerfile`, `frontend/Dockerfile`.
- Compose (`docker-compose.yml`, nombre cerrado): `sqlserver` + `api` + `spa`.
- nginx del SPA en Compose reenvía `/api`, `/health`, `/swagger` a `http://api:8080` (mismo origen, cookie Lax).
- API en contenedor: non-root, puerto 8080, healthcheck `/health/ready`.
- SQL Server no se publica fuera de `127.0.0.1`.
- En Azure, `API_BASE_URL` hace que nginx **no** proxifique; el browser llama al FQDN de la API.

## Alternativas rechazadas

- **Una sola imagen con API + SPA:** impide escalar y contradice Container Apps separados.
- **SPA servido por Kestrel:** mezcla estáticos y API; nginx es el borde del front.
- **SQL fuera de Compose:** el evaluador tendría que instalar SQL Server.
- **Renombrar a `compose.yaml`:** el repo ya cerró `docker-compose.yml`.

## Consecuencias

- Dos ciphertext locales: host (`127.0.0.1`) y Docker (`sqlserver`).
- No levantar a la vez Compose y `ng serve`/`dotnet run` (puertos 4200/5080).
- Workers de saga **no** tienen Dockerfile en este repo.

## Evidencia

- `docker-compose.yml`
- `frontend/nginx.conf`
- `frontend/docker/40-runtime-config.sh`
- Dockerfiles

## Cómo desafiar

`docker compose ps` healthy; abrir `:4200` y `:5080/health/ready`. En Azure, leer `/config.json` del SPA.
