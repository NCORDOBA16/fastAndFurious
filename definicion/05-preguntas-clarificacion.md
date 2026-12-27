# 05 — Ronda de preguntas de clarificación

**Estado:** Cerrada.  
**Cierre:** el usuario aceptó las recomendadas restantes (`para lo demás, ve con lo recomendado`) y pidió, además, diagrama entidad-relación y diagrama de la saga en Mermaid.  
**Fecha:** 26 de diciembre de 2026.

Las decisiones de esta tabla mandan sobre cualquier texto anterior marcado `[Por confirmar]`. HU, HT y plan de pruebas: `08`, `09`, `10`.

---

## Decisiones confirmadas

| ID | Respuesta | Decisión |
| --- | --- | --- |
| P-02 | A | Perfil **Líder Técnico Full Stack**. |
| P-03 | A | Repo Git **local** + `/arquitectura-aws-devops`. Conventional Commits. Sin remoto. |
| P-04 | A | Solo **EF Core** (migraciones, seeding, repositorios). |
| P-05 | B | Motor **SQL Server**. Local: imagen Docker. Azure: Azure SQL (T-02 B). |
| P-06 | A | NUnit + runner oficial de Angular + umbral **90%** ramas y líneas. |
| P-07 | A | Dockerfiles independientes + Compose (API + SPA + BD) + README también local. |
| P-08 | A | Desktop First según RT-06 (≥ 1280 px, adaptación controlada). |
| P-09 | A | Kilos adicionales proporcionales: `max(0, peso − 5) × valorKgAdicional`. Ej.: 5.1 kg → 45.200. |
| P-10 | A | “Hasta X” inclusivo. $100.000 → 1.0%; $100.000,01 → 1.5%. |
| P-11 | A | Valor declarado solo enteros COP. Tope inclusive $1.500.000. $1.500.001 rechaza. |
| P-12 | A | Dimensiones hasta 3 decimales. Volumen exacto. `≤ 1.2` válido. ADR-016. |
| P-13 | A | `decimal`, 2 decimales, `MidpointRounding.AwayFromZero`. Persistir ya redondeado. |
| P-14 | A | Obligatorio `GET` autenticado de tarifas, rangos, topes, IVA y ciudades. |
| P-15 | B | Cada cambio relevante llama `POST /cotizaciones` (solo lectura). El POST de venta recalcula. |
| P-16 | A | 400 validación de contrato; 422 tope de valor o volumen. |
| P-17 | A | Un solo usuario sembrado ve admisión y reporte. Sin roles técnicos distintos. |
| P-18 | B | Access token **15 min** + refresh token. |
| P-18b | A | Refresh en cookie `HttpOnly` `Secure` `SameSite=Strict`. Access token en memoria. |
| P-18c | A | Refresh de un solo uso. Logout revoca en BD. Reuso de un refresh rotado revoca la familia. |
| P-19 | A | `PasswordHasher<T>` de ASP.NET Identity. Hash, no cifrado. |
| P-20 | Otra | Swagger en todos los ambientes. Variable de entorno. Si no existe, default `false`. Nombre: `SWAGGER_ENABLED`. |
| P-21 | A | CC 6–10 dígitos; CE 6–12 alfanumérico; NIT 9–10 (DV opcional, sin algoritmo DIAN); Pasaporte 6–12 alfanumérico. |
| P-22 | A | Teléfono exactamente 10 dígitos. |
| P-23 | A | 32 capitales departamentales; Bogotá una sola vez. |
| P-24 | A | Origen y destino pueden ser la misma ciudad. |
| P-25 | A | Dirección: letras, números, espacio, `#`, `-`, `.`, `,`. |
| P-26 | A | Vista HTML imprimible + `window.print` (remesa y factura). |
| P-27 | A | La factura de demostración usa el mismo número de remesa. |
| P-28 | A | Solo el grid de HU-05 y la reimpresión. Sin búsqueda puntual extra. |
| P-29 | C | Mínimo HU-05 + fecha, total, paginación y filtro por remesa. |
| P-30 | A | El número se asigna solo si la venta persiste. Un rechazo no consume consecutivo. |
| P-31 | C | Azure + saga mínima de demostración. Anexo 2 AWS aparte. Dockerfiles independientes. |
| P-32 | A | JWT emitido por la API. Cognito no entra. |
| P-33 | A | Docker, Desktop First, NUnit y 90% forman parte de la entrega al evaluador. |
| P-33b | D | Polly solo en login, logout y refresh. Tope de demo: 3. Solo fallos transitorios. No reintentar 401/403. |
| P-33c | C | Polly en back y front. Topes por env **obligatorias**. Sin default silencioso. |
| P-34 | A | UI y documentos en español. |
| P-35 | A | Guardar UTC y mostrar America/Bogota. |
| P-36 | Cambio | Sin tabla de auditoría. Logs en `.txt` de Azure Blob. |
| P-36a | C | Login/refresh/logout/bloqueo/reintentos + middleware en archivo y terminal. |
| P-36b | A + JSON | Cada línea es un objeto JSON (JSON Lines). |
| P-36c | A | `auth-logs/yyyy-MM-dd.txt` UTC. Lifecycle 90 días. |
| P-36d | C | Contenedor privado. Secreto del container + env. Sin Managed Identity. |
| P-37 | — | Log con UTC e IP. |
| P-37a | A | Bloqueo tras **5** logins fallidos consecutivos en ventana de **15 min**. |
| P-37b | A | Columnas en usuarios: `IsBlocked`, `BlockedAtUtc`, `FailedLoginCount`. |
| P-37c | A | El bloqueo expira a los **15 minutos**. |
| P-37d | A | API: 403 + `USER_BLOCKED`. Front limpia sesión y va a `/usuario-bloqueado`. |
| P-38 | — | Usuario bloqueado: el front lo saca de cualquier ventana. |
| P-39 | A | Wrapper `{ errors, message, data, succeeded, httpCode }`. Sin ProblemDetails al cliente. |
| T-01 | A | RG, ACR, Container Apps (API, SPA y workers de saga), Azure SQL, Service Bus, Log Analytics. |
| T-02 | B | Azure SQL Database. |
| T-03 | A | Azure Container Registry. |
| T-04 | A | Topics + subscriptions. Terraform crea namespace, topics y subscriptions. |
| T-05 | A | Coreografía. Sin orquestador central. Sin MassTransit. |
| T-06 | A | `venta-registrada` → `pdf`, `auditoria`. `pdf-generado` → `dian`. `factura-validada` → `notificacion`. DLQ nativa. |
| T-07 | B | Estado Terraform local. `.tfstate` no se commitea. |
| T-08 | A | Un solo ambiente de demostración. |
| T-09 | B | Secretos en Container Apps, referenciados por env. Sin Key Vault. |
| T-10 | A | Servicios públicos con TLS y firewall de BD. |
| T-11 | A | Terraform en el repo + README. No se aplica en esta fase. |
| T-12 | A | Application Insights + Log Analytics, creados por Terraform. |
| T-13 | A | PDF de la saga en Azure Blob con versionado. HTML de F2 coexiste. |
| T-14 | C | Dos diagramas: AWS (enunciado) y Azure (runtime real). |
| T-15 | A | Un root module Terraform. |
| T-16 | B | Dockerfile por app + `docker-compose.yml`. |
| T-17 | — | Todo recurso Azure con Terraform. |
| T-18 | B | El mismo Storage Account guarda logs `auth-logs` y PDFs de la saga. |
| RT-W | — | Response Pattern en backend; unwrap en frontend. |
| RT-Q | — | Angular conserva query params (`queryParamsHandling: 'preserve'`). |
| RT-S | — | Ardalis Specification **10.0.0** (última MIT). |
| RT-N | — | NUnit estable más reciente; aserciones solo `Assert.That`. |
| RT-SW | — | Todo endpoint creado se documenta para que Swagger muestre esa documentación. |
| RT-ER | — | Entrega diagrama modelo entidad-relación en Mermaid. |
| RT-SG | — | Entrega diagrama de la saga en Mermaid. |
| RT-MAP | — | Mapeo de DTOs con Mapster 10.0.16 (MIT). AutoMapper no se usa. |

---

## Precisiones de cierre (no reabren la ronda)

Estas precisiones materializan decisiones ya aceptadas. No son preguntas nuevas.

1. **JWT:** HMAC-SHA256. Secreto, issuer y audience por variable de entorno. Claims mínimos: `sub`, nombre de usuario.
2. **Refresh:** vigencia **8 horas**. Se persiste **hasheado** en `RefreshTokens`. El access vive 15 min en memoria del SPA.
3. **Cookie y orígenes:** en Compose, nginx del SPA puede hacer de mismo origen hacia la API. Si en Azure SPA y API quedan en orígenes distintos, CORS lleva `AllowCredentials` y la cookie usa `SameSite=None` + `Secure` para que el refresh funcione. El enunciado sigue pidiendo header Bearer para el access token.
4. **Swagger de demo:** Compose y Container App de la API declaran `SWAGGER_ENABLED=true`. Sin la variable, Swagger no se expone.
5. **Polly:** `AUTH_RETRY_MAX_ATTEMPTS=3` y `AUTH_RETRY_BASE_DELAY_MS` documentados. Si falta alguna, no hay default silencioso.
6. **Catálogo P-23 A:** Leticia, Medellín, Arauca, Barranquilla, Cartagena, Tunja, Manizales, Florencia, Yopal, Popayán, Valledupar, Quibdó, Montería, Bogotá, Inírida, San José del Guaviare, Neiva, Riohacha, Santa Marta, Villavicencio, Pasto, Cúcuta, Mocoa, Armenia, Pereira, San Andrés, Bucaramanga, Sincelejo, Ibagué, Cali, Mitú, Puerto Carreño.
7. **Anexo 2 vs runtime:** el diseño AWS conserva RDS PostgreSQL y SQS. El runtime de la prueba usa Azure SQL, Service Bus y Blob.
8. **Diagramas extra pedidos:** ER y saga en Mermaid, dentro de `03-arquitectura-c4.md`.
9. **Mapeo de DTOs:** Mapster 10.0.16 + Mapster.DependencyInjection. ADR-020.

La ronda bloqueante quedó cerrada. Siguiente fase: Historias de Usuario, Historias Técnicas y plan de pruebas.
