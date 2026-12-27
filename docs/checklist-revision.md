# Checklist de revisión — líder técnico

Marque evidencia, no intención. Detalle de gaps: [limitaciones-y-riesgos.md](limitaciones-y-riesgos.md). Plan de tiempo: [README.md](README.md).

## A. Comprensión (10 min)

- [ ] El candidato / el repo distingue runtime Azure vs Anexo 2 AWS.
- [ ] Queda claro que Domain no depende de EF ni HTTP.
- [ ] Queda claro que la API descifra la cadena; no hay texto plano en env de runtime.
- [ ] Queda claro seed insert-only y `RemesaSeq` 1000001.

## B. Arquitectura

- [ ] Cuatro proyectos backend; Api es composition root.
- [ ] Casos de uso `IUseCase`; sin MediatR; sin AutoMapper.
- [ ] Mapster 10.0.16 solo fuera de Domain.
- [ ] Ardalis.Specification **10.0.0** (no 15.x).
- [ ] Un `DbContext`; `Migrate()`; no `EnsureCreated`.
- [ ] Cotización de solo lectura; venta recalcula.
- [ ] SPA Standalone + Signals; unwrap del wrapper; `queryParamsHandling: 'preserve'`.
- [ ] Dockerfile API y Dockerfile SPA independientes; Compose con SQL Server.
- [ ] Diagramas de [diagramas.md](diagramas.md) coinciden con carpetas y FQDN.

Preguntas de corte:

- [ ] ¿Infrastructure registra `IEventPublisher` → `LocalEventPublisher`? (sí, hoy)
- [ ] ¿Hay proyecto worker en el repo? (no)

## C. Seguridad

- [ ] JWT HMAC-SHA256; issuer `FastAndFurious`; audience `FastAndFurious.Spa`.
- [ ] Access 15 min en memoria del SPA; no `localStorage`.
- [ ] Refresh HttpOnly, hash SHA-256 en BD, rotación, reuso revoca familia.
- [ ] Password `PasswordHasher<Usuario>`.
- [ ] 5 fallos / 15 min → 403 `USER_BLOCKED`.
- [ ] CORS con `AllowCredentials` y orígenes explícitos.
- [ ] Local: `SameSite=Lax`, `Secure=false`. Azure: `SameSite=None`, `Secure=true`.
- [ ] AES-256-GCM; clave 32 bytes; sin fallback.
- [ ] Swagger default off.
- [ ] Logs de auth sin tokens ni passwords (`AuthAuditLog` serializa tipo, IP, usuario, detail).
- [ ] Secretos de demo en `.env.example` y `launchSettings.json` reconocidos como riesgo.
- [ ] Contraseña `adminDB` ausente del repo.
- [ ] Terraform state y tfvars gitignored.

Riesgos a aceptar o rechazar explícitamente:

- [ ] `SameSite=None` + CORS credentials (CSRF residual; no hay antiforgery token).
- [ ] SQL pública + `AllowAllWindowsAzureIps`.
- [ ] Sin Key Vault (T-09 B: secretos de Container App).
- [ ] JWT_SECRET sin mínimo de longitud en la API.

## D. Dominio y persistencia

- [ ] Tres ejemplos oficiales al centavo.
- [ ] 5.1 kg → bruto 45200.
- [ ] 1500000 permitido; 1500001 → 422.
- [ ] Volumen 1.2 permitido; mayor → 422.
- [ ] Rechazo no consume consecutivo.
- [ ] Parámetros leídos de BD en cada cotización/venta.
- [ ] Cambio de IVA sobrevive al reinicio.

## E. Tests y calidad

- [ ] NUnit + solo `Assert.That`.
- [ ] `Category=Oficial` en verde.
- [ ] Cobertura backend ≥ 90 % líneas y ramas (`scripts/check-backend-coverage.ps1`).
- [ ] `ng test --coverage` ≥ 90 %.
- [ ] Revisar fixtures `Coverage*` : ¿suben el porcentaje sin afirmar comportamiento de negocio?
- [ ] Tests de API documentan dependencia de SQL Server real.
- [ ] No hay CI en el repositorio.

## F. Docker e IaC

- [ ] Compose: health SQL → API ready → SPA.
- [ ] API imagen non-root (`USER 1001`).
- [ ] nginx Compose proxy `/api`; Azure SPA usa `API_BASE_URL`.
- [ ] Terraform reutiliza SQL (data sources).
- [ ] `terraform validate` con versión ≥ 1.14.
- [ ] Inventario [inventario-recursos.md](inventario-recursos.md) coincide con `az resource list`.
- [ ] No aplicar ni destruir durante la revisión.

## G. Operación

- [ ] `/health/live` `/ready` `/health` locales y Azure.
- [ ] Swagger Azure y local.
- [ ] Login demo en SPA Azure.
- [ ] README apunta a este paquete.

## H. Limitaciones que deben quedar dichas en voz alta

- [ ] Saga/Blob/Insights de Azure no cableados en la API.
- [ ] Código de workers ausente del repo.
- [ ] Logs RF-17 en disco del contenedor, no Blob.
- [ ] SQL en centralus, compute en eastus.
- [ ] Documentos viejos (`guides/despliegue.md`, T-11) desfasados respecto al apply y al firewall.
- [ ] Polly del SPA no lee env de runtime.

## I. Puntuación sugerida (el revisor ajusta)

| Área | Peso sugerido | Nota 1–5 | Evidencia |
| --- | --- | --- | --- |
| Dominio y criterios oficiales | 20 % | | |
| Arquitectura hexagonal y contratos | 15 % | | |
| Seguridad auth y secretos | 15 % | | |
| Frontend y UX de escritorio | 10 % | | |
| Tests y 90 % | 15 % | | |
| Docker local | 10 % | | |
| IaC y Azure | 10 % | | |
| Honestidad de gaps / docs | 5 % | | |

Un 5 en IaC exige no confundir “Service Bus creado” con “saga Azure ejecutándose”.
