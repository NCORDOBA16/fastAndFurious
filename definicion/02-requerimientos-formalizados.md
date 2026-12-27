# 02 — Requerimientos formalizados

**Estado:** Cerrado tras la ronda de `05-preguntas-clarificacion.md`.  
**Perfil (P-02 A):** Líder Técnico Full Stack.  
**Runtime (P-31 C):** Azure + saga mínima de demostración. Anexo 2 AWS aparte. Terraform para todo recurso Azure (T-17).  
**Motor (P-05 B / T-02 B):** SQL Server local; Azure SQL Database.  
**Trazabilidad:** F1 correo, F2 prueba Full Stack, F3 Anexo 2, F4 instrucción de formalización.

---

## 1. Requerimientos funcionales (RF) — Prueba principal

### RF-01 Autenticación JWT, refresh y logout

**Origen.** F2 §2, HU-01. Refresh/logout: P-33. Detalle: P-18, P-18b, P-18c, P-19.

1. `POST` de autenticación valida usuario y contraseña contra el hash de `PasswordHasher<T>` (P-19 A).
2. Credenciales válidas retornan JWT HMAC-SHA256 con expiración **15 min**, issuer, audience y claims (`sub`, usuario).
3. Credenciales inválidas retornan 401 y no emiten token.
4. El refresh viaja en cookie `HttpOnly` `Secure` `SameSite=Strict` (o `None`+`Secure` si SPA y API son orígenes distintos). Access token solo en memoria del SPA. Refresh de un solo uso; vigencia 8 horas; se persiste hasheado.
5. Logout revoca el refresh en BD. Reuso de un refresh ya rotado revoca la familia.
6. Polly limita reintentos en login, logout y refresh, en backend y frontend. No reintenta 401/403. Topes por env obligatorias (`AUTH_RETRY_MAX_ATTEMPTS`, `AUTH_RETRY_BASE_DELAY_MS`). Demo: 3 intentos.
7. No hay registro ni administración de usuarios.
8. El README documenta las credenciales del usuario sembrado.

### RF-02 Protección de endpoints y Swagger

1. Sin Bearer válido, la API responde **401**.
2. Login y refresh son anónimos. Logout exige sesión.
3. Swagger en todos los ambientes, controlado por `SWAGGER_ENABLED`. Si la variable no existe, default `false` (P-20).
4. Con Swagger habilitado, se autentica con Bearer.
5. Todo endpoint creado está documentado. Swagger muestra resumen, descripción, parámetros, cuerpo, códigos HTTP y el Response Pattern.

### RF-03 Carga inicial idempotente

1. Si el usuario de prueba no existe, se inserta con hash `PasswordHasher<T>`.
2. Si un parámetro o ciudad ya existe, **no** se actualiza.
3. Reiniciar después de cambiar un porcentaje en BD conserva el valor modificado.
4. La primera venta persistida es **1000001**.

### RF-04 Catálogo de ciudades

1. 32 capitales departamentales; Bogotá una sola vez (P-23 A). Lista en `05`.
2. El frontend obtiene el catálogo de la API.
3. Origen y destino son obligatorios. Pueden ser la misma ciudad (P-24 A).

### RF-05 Captura de remitente y destinatario

1. Tipo de documento: CC, CE, NIT, Pasaporte.
2. Número: CC 6–10 dígitos; CE 6–12 alfanumérico; NIT 9–10 (DV opcional); Pasaporte 6–12 alfanumérico (P-21 A).
3. Primer nombre y primer apellido obligatorios; solo letras, tildes y ñ.
4. Segundo nombre y segundo apellido opcionales; misma regla si se informan.
5. Dirección: letras, números, espacio, `#`, `-`, `.`, `,` (P-25 A).
6. Teléfono: exactamente 10 dígitos (P-22 A).
7. Las mismas reglas en Angular y en backend.

### RF-06 Paquete y control volumétrico

1. Dimensiones y peso decimales `> 0`. Dimensiones hasta 3 decimales.
2. Volumen = largo × ancho × alto, sin redondear. Se acepta `≤ 1.2`. Se rechaza `> 1.2` (P-12 A).
3. Valor declarado entero COP `> 0`. Tope inclusive $1.500.000. $1.500.001 rechaza (P-11 A).
4. Topes leídos de BD.

### RF-07 Liquidación por peso

1. Si `0 < peso ≤ pesoBase` (default 5 kg), bruto = tarifa base (default $45.000).
2. Si `peso > pesoBase`, bruto = tarifa base + valorKgAdicional × `max(0, peso − pesoBase)` (P-09 A). Ej.: 5.1 kg → 45.200.
3. Ejemplos oficiales: 4 kg → 45.000,00; 8 kg → 51.000,00; 15 kg → 65.000,00.

### RF-08 Cargo por valor declarado

1. Bordes inclusivos en el “hasta” (P-10 A): ≤ 100.000 → 1.0%; ≤ 500.000 → 1.5%; ≤ 750.000 → 2.5%; ≤ 1.000.000 → 3.0%; ≤ 1.500.000 → 4.0%; `>` 1.500.000 bloquea.
2. Cargo = valor bruto × porcentaje.
3. Ejemplos: 45.000 × 1.0% = 450,00; 51.000 × 2.5% = 1.275,00; 65.000 × 4.0% = 2.600,00.

### RF-09 IVA y total

1. IVA = subtotal × tasa (default 19%). Total = subtotal + IVA.
2. Redondeo a 2 decimales con `MidpointRounding.AwayFromZero` en cargo, IVA y total. Se persisten ya redondeados (P-13 A).
3. Ejemplos: IVA 8.635,50 / total 54.085,50; 9.932,25 / 62.207,25; 12.844,00 / 80.444,00.

### RF-10 Preliquidación reactiva

1. Signals (`signal`, `computed`, `effect`) para estado y validaciones.
2. Parámetros desde la API (`GET` autenticado, P-14 A).
3. Cada cambio relevante llama `POST /cotizaciones` de solo lectura (P-15 B). El POST de venta igual recalcula.
4. Si hay tope violado, la UI bloquea la confirmación.

### RF-11 Confirmación y consecutivo

1. El backend ignora totales del cliente y recalcula en Dominio.
2. Primera venta persistida: **1000001**; luego +1. `SEQUENCE` de SQL Server en la misma transacción.
3. Un rechazo no consume consecutivo (P-30 A).
4. La pantalla de éxito muestra el número de remesa.

### RF-12 y RF-13 Impresión

1. Remesa: número, remitente, destinatario, ciudades, direcciones, peso, volumen, valor declarado.
2. Factura siempre a nombre del remitente; discrimina bruto, IVA y total; usa el mismo número de remesa (P-27 A).
3. Reimpresión lee datos persistidos.
4. Medio: vista HTML + `window.print` (P-26 A).
5. DIAN real fuera de alcance. La saga de demostración usa stub.

### RF-14 Reporte

1. Columnas HU-05 + fecha y total (P-29 C).
2. Paginación y filtro por número de remesa.
3. Cada fila: “Imprimir Guía” e “Imprimir Factura”.
4. Listado exige JWT. No hay consulta puntual fuera del grid (P-28 A).
5. Un solo usuario sembrado ve admisión y reporte (P-17 A).

### RF-15 Parametrización en vivo

1. Tarifas, rangos, topes e IVA en BD.
2. Un cambio en BD se refleja sin recompilar.
3. El seeding no restaura defaults.
4. `GET` autenticado de parámetros y ciudades es obligatorio (P-14 A).

### RF-16 Validación y errores

1. Validación estricta en servidor.
2. Contrato inválido: **400**. Tope de valor o volumen: **422** (P-16 A). Recurso inexistente: **404**. Usuario bloqueado: **403** + `USER_BLOCKED`.
3. Cuerpo siempre Response Pattern `{ errors, message, data, succeeded, httpCode }`.
4. Interceptor global en el front. Middleware en el back logea al Blob y a la terminal.

### RF-17 Auditoría

1. JSON Lines en `auth-logs/yyyy-MM-dd.txt` (UTC): login, refresh, logout, bloqueo, reintentos Polly y excepciones del middleware.
2. También stdout. UTC + IP. Sin secretos ni tokens.
3. Contenedor privado. Lifecycle 90 días. Mismo Storage Account que los PDF de la saga (T-18 B).

### RF-18 Usuario bloqueado

1. Tras 5 logins fallidos consecutivos en 15 min, `IsBlocked=true` (P-37a A).
2. El bloqueo expira a los 15 minutos (P-37c A).
3. Flag en la tabla de usuarios (P-37b A).
4. 403 `USER_BLOCKED`. El front limpia sesión y navega a `/usuario-bloqueado` (P-37d A).

### RF-19 Saga mínima de demostración

1. Tras persistir la venta, la API publica `venta-registrada` y responde la remesa sin esperar PDF/DIAN.
2. Coreografía (T-05 A): worker PDF → `pdf-generado` → stub DIAN → `factura-validada` → notificación stub.
3. PDF en Blob con versionado. Fallos van a DLQ. Consumidores idempotentes por remesa + etapa.

---

## 2. Requerimientos técnicos (RT)

### RT-01 Hexagonal .NET 10
Dominio puro. Casos de uso con `IUseCase<TRequest,TResponse>`. DI nativo. Sin MediatR ≥ 13 ni AutoMapper. Mapeo de DTOs con Mapster 10.0.16 (MIT). Domain no referencia Mapster.

### RT-02 Persistencia
SQL Server + EF Core + Ardalis Specification 10.0.0. Azure SQL en runtime Azure. Migraciones en README. Diagrama ER en Mermaid (RT-ER).

### RT-03 Seguridad
JWT HMAC-SHA256. Hash Identity. Secretos por env. Refresh hasheado en BD.

### RT-04 Contratos
Response Pattern. Swagger documentado y conmutado por env. Middleware `IExceptionHandler`.

### RT-05 Angular 22+
Standalone, Signals, unwrap, preserve query params, cookie credentials en refresh, guards, pantalla de bloqueo, UI en español, fechas America/Bogota.

### RT-06 Desktop First (P-08 A)
Breakpoints 1280 / 1024 / 768. Formulario en dos columnas desde 1280. Grid completo en escritorio.

### RT-07 Calidad
NUnit 5.x + `Assert.That`. Cobertura ≥ 90% ramas y líneas. README completo. ER y saga en Mermaid.

### RT-08 Contenedores
Dockerfile por app + Compose (API + SPA + SQL Server) + README local. Publicación Azure con Terraform.

### RT-09 Diagramas pedidos
- Modelo entidad-relación en Mermaid.
- Diagrama de la saga (Azure runtime y, en Anexo 2, el flujo SQS) en Mermaid.

---

## 3. RNF

- **RNF-01** Cotización remota con debounce; venta en una transacción.
- **RNF-02** Cero confianza en totales del cliente; CORS con credentials si hay cookie; hash y secretos fuera del repo.
- **RNF-03** Logs de auth, venta y rechazo; correlation id = remesa cuando exista.
- **RNF-04** Dominio testeable sin BD; sin licencias comerciales.
- **RNF-05** Compose + ejecución local documentada; tests también en flujo Docker.
- **RNF-06** ≥ 90% ramas y líneas; 3 ejemplos y 3 rechazos al 100%.
- **RNF-07** Flujo de escritorio completo sin cambio de contexto innecesario.
- **RNF-08** UI y documentos en español. Persistencia UTC; display America/Bogota.

---

## 4. Anexo 2 y runtime Azure

- Diseño AWS: Fargate, RDS PostgreSQL, SQS/DLQ, S3+KMS, JWT propio (P-32 A). Diagrama único F3.
- Runtime: Container Apps, Azure SQL, Service Bus topics, Blob, Insights. Diagrama Azure aparte (T-14 C).
- Terraform root module, estado local, un ambiente demo, no se aplica en esta fase (T-07, T-08, T-11, T-15).
- Red pública + TLS + firewall SQL (T-10 A).

---

## 5. Fuera de alcance

- CRUD de usuarios y roles diferenciados.
- Anulación de ventas.
- DIAN real.
- Aplicar Terraform a una suscripción en esta fase.
- Reescribir el Anexo 2 de AWS a Azure (se entregan ambos diagramas).

---

## 6. Trazabilidad

| Requisito | Fuente | Estado |
| --- | --- | --- |
| RF-01 a RF-18 | F2 + aclaraciones | Cerrado |
| RF-19 | P-31 C, T-04 a T-06, T-13 | Cerrado |
| RT-01 a RT-09 | F2, F4, requisitos propios | Cerrado |
| RNF-01 a RNF-08 | F2, F4 | Cerrado |
| RF-A2 / RNF-A2 | F3 | Diseño; T-14 C |
