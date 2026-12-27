# Limitaciones conocidas y riesgo residual

Documento para el revisor. Describe el sistema **como está**, no el C4 ideal de `definicion/03`.

## 1. Saga Azure no cableada (impacto alto en HT-09 / RF-19)

`AddInfrastructure` registra `IEventPublisher` → `LocalEventPublisher` y el hosted service `LocalSagaWorker`. Tras la venta, la coreografía PDF → DIAN stub → notificación ocurre **en el proceso de la API**, con archivos en `SAGA_DATA_PATH`.

Terraform y Azure sí tienen:

- namespace `sb-faf-demo-ja4dop2c` y topics
- storage `stfafdemoja4dop2c` con `auth-logs` y `pdfs`
- workers `ca-faf-demo-pdf|dian|notificacion|auditoria` Running con imágenes ACR

La API de Container Apps recibe `SERVICEBUS_CONNECTION_STRING`, `AZURE_STORAGE_CONNECTION_STRING`, `AUTH_LOGS_CONTAINER`, `PDF_CONTAINER`. **Ningún `.cs` de `backend/src` lee esas variables.**

Consecuencia: una venta en Azure **no** publica a Service Bus. Los workers, aunque consuman el bus, no reciben eventos de esta API. El PDF de saga Azure (T-13) no lo escribe este código.

Además, **no hay** Dockerfiles ni proyectos worker en el repositorio. Las imágenes `worker-*:demo` existen en ACR; su fuente no es revisable aquí.

Aceptable como demo local de coreografía. No aceptable si el criterio de puntuación exige Service Bus en el runtime Azure.

## 2. Logs de autenticación (RF-17 / HT-07) parciales

`AuthAuditLog` escribe JSON Lines a stdout y a `auth-logs/yyyy-MM-dd.txt` bajo `AppContext.BaseDirectory`. En Docker eso es el filesystem del contenedor (volumen Compose `api-auth-logs`). En Azure, sin volumen, el archivo es efímero.

No hay cliente Blob. El lifecycle de 90 días del Storage no aplica a estos logs.

## 3. Application Insights no instrumentado

La Container App recibe `APPLICATIONINSIGHTS_CONNECTION_STRING`. Los `.csproj` no referencian el SDK de Insights. La telemetría de aplicación no está en código. Log Analytics del environment puede recoger stdout de la plataforma; eso no se re-verificó con consultas Kusto en esta revisión.

## 4. Secretos de demo en el repositorio

`.env.example` y `launchSettings.json` incluyen JWT de desarrollo, clave AES y ciphertext de demo. Sirven para que el evaluador arranque sin fricción. Un atacante con el repo puede descifrar la cadena **local** de demo. No incluyen la password de `adminDB`.

Riesgo residual: reutilizar esos valores en Azure. El apply de demo no debería reutilizar el JWT local; esta revisión **no leyó** el secreto vivo de la Container App.

## 5. Cookie `SameSite=None` en Azure

SPA y API tienen orígenes HTTPS distintos. Terraform fija `COOKIE_SAMESITE=None` y `COOKIE_SECURE=true`. Verificado en la app viva. CORS permite solo el origen del SPA y `AllowCredentials`.

Riesgo residual CSRF sobre `/api/auth/refresh` y `/logout`: no hay token antiforgery. Mitigación parcial: refresh de un solo uso y CORS. Un sitio malicioso no lee la respuesta por CORS, pero el navegador puede enviar la cookie en POST cross-site si `SameSite=None`.

En Compose el riesgo baja: mismo origen vía nginx y `SameSite=Lax`.

## 6. Azure SQL

- Región **centralus** vs compute **eastus**: latencia y costo de egress.
- SKU **Basic**.
- Acceso público **Enabled**, regla `AllowAllWindowsAzureIps`, más una IP de cliente.
- Terraform no endurece red (decisión de reuso).
- Login de aplicación SQL = administrador `adminDB` (privilegio amplio).

`guides/despliegue.md` aún dice acceso público Disabled. Tratar esa guía como desactualizada en ese párrafo.

## 7. Formalización vs realidad de apply

`T-11 A` y varios README decían “no aplicar Terraform en esta fase”. Hay `rg-faf-demo`, state serial 35 e imágenes `*:demo`. El código IaC es revisable; el “no apply” ya no describe el mundo.

Estado local: perder `terraform.tfstate` complica el siguiente plan. El state contiene secretos.

## 8. Seed y readiness

Insert-only + `StartupVerifier` que comprueba el hash contra `SEED_PASSWORD`. Rotar el password de demo sin borrar el usuario deja la API **not ready**.

## 9. Polly

Backend: env obligatorias, sin default. Frontend: `authRetryMaxAttempts` y `authRetryBaseDelayMs` compilados en `environment*.ts`. Cambiar el tope en Azure **no** cambia el SPA sin rebuild.

Polly del backend reintenta excepciones transitorias, no códigos HTTP. El de login envuelve el caso de uso: un 401 de credenciales no es excepción transitoria.

## 10. Tests

- API tests necesitan SQL Server local; no hay Testcontainers.
- Fixtures `CoverageBranchTests`, `CoverageGapTests`, `CoverageRemainingBranchTests` existen para ramas. El revisor debe leer si las aserciones son de comportamiento o de cobertura.
- Coverlet excluye migraciones.
- Sin pipeline CI, el 90 % no se enforce en PR.
- Compose no ejecuta tests (RNF-05 lo pedía en flujo Docker).

## 11. Health y proceso

Si migrate/seed falla, `DatabaseInitializer` marca failed **y relanza**. El proceso puede caer; Compose/Azure reintentan. `/health/ready` 503 mientras tanto.

`/health/live` no mira SQL: un orquestador que solo mire liveness puede enviar tráfico a una API no ready. Por eso las probes Azure usan `/health/ready`.

## 12. Frontend Azure

Cuando `API_BASE_URL` está definido, nginx del SPA **no** proxifica `/api`. El browser habla directo a la API. Correcto para cookie `None`. Un `API_BASE_URL` mal escrito rompe login y health.

`ng serve` no proxifica `/swagger` (sí `/api` y `/health`). Swagger local: puerto 5080.

## 13. JWT y reloj

`ClockSkew` 30 s. Access 15 min fijos en `JwtOptions`. Refresh 8 h fijos en `LoginUseCase`. No hay rotación de `JWT_SECRET` sin invalidar tokens.

Refresh hasher: SHA-256 hex, no `PasswordHasher`. Adecuado para tokens de alta entropía (64 bytes RNG); distinto del hash de passwords.

## 14. ProblemDetails

`AddProblemDetails()` está en `Program.cs`. El contrato al cliente lo escribe `ApiExceptionHandler` y los challenge JWT. Queda un riesgo menor si algún middleware responde ProblemDetails antes del handler.

## 15. Cross-cutting menores

- `TreatWarningsAsErrors` es `false`.
- Remitente/destinatario en JSON: simple, menos consultable.
- Un solo usuario; sin roles (P-17 A, aceptado).
- DIAN real fuera de alcance.
- ACR extra `acrfastandfuriousdev` en el RG de SQL: no gestionado por este módulo.
- Imagen API instala `wget` para healthcheck; superficie extra mínima.
- nginx SPA corre como la imagen oficial (root).

## 16. Qué sí está sólido (para no sesgar la revisión)

- Liquidación de dominio testeable y alineada a los ejemplos oficiales.
- Recalculo en servidor; SEQUENCE en transacción.
- Seed insert-only verificado al arranque.
- Contrato único y Swagger conmutable.
- AES obligatorio, sin fallback.
- Hexagonal real (Domain vacío de infraestructura).
- Compose usable; Azure SPA/API healthy el 27-dic-2026.
- Terraform reutiliza SQL en lugar de crear una segunda base.

## 17. Residual que el líder debe decidir

1. ¿La demo local de saga basta para RF-19, o se exige el bus?
2. ¿Los secretos de `.env.example` son aceptables en una prueba?
3. ¿`SameSite=None` es aceptable sin antiforgery?
4. ¿SQL Basic pública con admin `adminDB` es aceptable para demo?
5. ¿La ausencia de CI invalida HT-11 / ADR-012?
