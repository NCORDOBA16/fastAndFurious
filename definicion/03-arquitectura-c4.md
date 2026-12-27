# 03 — Modelado de arquitectura C4, ER y saga (Mermaid)

**Estado:** Cerrado tras la ronda de clarificación.  
**Notación:** `C4Context`, `C4Container`, `C4Component`, `classDiagram`, `erDiagram`, `flowchart`.  
**Runtime:** Azure + saga de demostración (P-31 C). Anexo 2: diagrama AWS aparte (T-14 C).

Leyenda: Persona, sistema/contenedor/componente, sistema externo, relación con protocolo.

---

## Nivel 1 — Contexto (`C4Context`)

```mermaid
C4Context
    title Nivel 1 - Contexto del sistema de admision logistica

    Person(operador, "Operador / Coordinador", "Unico usuario sembrado. Ve admision y reporte")
    Person(evaluador, "Evaluador tecnico", "Cambia parametros en BD y reinicia la app")

    System(sistema, "Sistema de Admision, Liquidacion y Facturacion", "JWT, admision, liquidacion parametrizada, remesa, factura HTML, reporte y saga demo")

    System_Ext(bdAdmin, "Cliente de base de datos", "Edicion en vivo de tarifas")
    System_Ext(dian, "Stub DIAN", "Saga de demostracion; DIAN real solo Anexo 2")
    System_Ext(notify, "Stub notificacion", "Email/SMS de demostracion")

    Rel(operador, sistema, "Login, admision, impresion y reporte", "HTTPS / HTTP local")
    Rel(evaluador, bdAdmin, "Modifica tarifas y porcentajes")
    Rel(sistema, bdAdmin, "Lee y persiste", "SQL")
    Rel(sistema, dian, "Transmite factura stub", "Service Bus")
    Rel(sistema, notify, "Notifica stub", "Service Bus")
```

- Un solo usuario autenticado cubre operador y coordinador (P-17 A).
- El evaluador edita SQL Server / Azure SQL; no hay CRUD de parámetros.
- DIAN y notificación del runtime son stubs de la saga. El Anexo 2 los diseña como proveedores reales.

---

## Nivel 2 — Contenedores locales (`C4Container`)

```mermaid
C4Container
    title Nivel 2 - Contenedores locales con Compose

    Person(operador, "Operador / Coordinador", "Personal autenticado")

    System_Boundary(solucion, "Solucion Full Stack local") {
        Container(spa, "Frontend Angular 22+", "Angular, Standalone, Signals, nginx", "Login, admision, cotizacion, impresion HTML, reporte. Desktop First")
        Container(api, "API REST .NET 10", "ASP.NET Core, Hexagonal", "JWT, Response Pattern, Swagger documentado por SWAGGER_ENABLED")
        ContainerDb(db, "SQL Server", "Docker", "Usuarios, refresh, parametros, ciudades, ventas, secuencia")
        Container(compose, "Docker Compose", "Red interna", "API + SPA + SQL Server, env obligatorias")
    }

    Rel(operador, spa, "Usa", "HTTP")
    Rel(spa, api, "JSON + Bearer; cookie refresh", "HTTP")
    Rel(api, db, "EF Core", "SQL / TCP")
    Rel(compose, spa, "Publica")
    Rel(compose, api, "Publica")
    Rel(compose, db, "Red interna")
```

- El SPA no habla con la BD.
- Compose incluye SQL Server. README también documenta ejecución local sin Docker (P-07 A).
- En local, Blob/Service Bus pueden usar emulador o un adaptador de demo documentado; Azure es el runtime de publicación.

### Nivel 2b — Runtime Azure (T-14 C)

```mermaid
C4Container
    title Nivel 2b - Runtime Azure de la prueba

    Person(operador, "Operador", "Navegador")

    System_Boundary(azure, "Azure - ambiente unico de demostracion") {
        Container(spa, "Container App SPA", "Angular + nginx", "HTTPS")
        Container(api, "Container App API", ".NET 10", "Venta sincrona + publica evento")
        Container(wPdf, "Worker PDF", "Container App", "Genera PDF demo y publica pdf-generado")
        Container(wDian, "Worker DIAN stub", "Container App", "Valida y publica factura-validada")
        Container(wNtf, "Worker notificacion stub", "Container App", "Consume factura-validada")
        Container(wAud, "Worker auditoria", "Container App", "Consume venta-registrada")
        ContainerDb(sql, "Azure SQL Database", "SQL Server", "Datos de negocio")
        Container(sb, "Service Bus", "Topics + subscriptions + DLQ", "Coreografia")
        Container(blob, "Storage Account", "Blob", "auth-logs y PDFs versionados")
        Container(insights, "App Insights + Log Analytics", "Observabilidad", "Traza por remesa")
        Container(acr, "ACR", "Imagenes", "API, SPA, workers")
    }

    Rel(operador, spa, "HTTPS")
    Rel(spa, api, "Bearer + cookie refresh", "HTTPS")
    Rel(api, sql, "EF Core", "SQL")
    Rel(api, sb, "Publica venta-registrada")
    Rel(sb, wPdf, "sub pdf")
    Rel(sb, wAud, "sub auditoria")
    Rel(wPdf, blob, "Guarda PDF")
    Rel(wPdf, sb, "Publica pdf-generado")
    Rel(sb, wDian, "sub dian")
    Rel(wDian, sb, "Publica factura-validada")
    Rel(sb, wNtf, "sub notificacion")
    Rel(api, blob, "Append auth-logs")
    Rel(api, insights, "Telemetria")
```

Terraform crea todos estos recursos (T-01, T-15, T-17). Secretos en Container Apps + env (T-09 B). No se aplica en esta fase (T-11 A).

### Nivel 2c — Contenedores lógicos AWS (Anexo 2)

```mermaid
C4Container
    title Nivel 2c - Contenedores logicos AWS

    Person(operador, "Operador", "Navegador")

    System_Boundary(aws, "Plataforma AWS") {
        Container(cdn, "CloudFront + S3", "SPA Angular", "HTTPS")
        Container(edge, "WAF + ALB", "Borde", "Proteccion y balanceo")
        Container(api, "API Admision", "ECS Fargate .NET 10", "Venta < 500 ms")
        Container(workerPdf, "Worker PDF", "ECS Fargate", "Remesa y factura PDF")
        Container(workerDian, "Worker DIAN", "ECS Fargate", "Transmite con reintentos")
        Container(workerNtf, "Worker Notificacion", "ECS Fargate", "Email/SMS")
        ContainerDb(rds, "RDS PostgreSQL Multi-AZ", "SQL", "Ventas y parametros")
        Container(sqs, "SQS + DLQ", "Colas", "Desacoplo")
        Container(s3pdf, "S3 documentos", "PDF + KMS", "Custodia inmutable")
        Container(secrets, "Secrets Manager", "Secretos", "JWT, BD, DIAN")
    }

    System_Ext(dian, "Proveedor DIAN", "3-10 s, caidas")
    System_Ext(ses, "SES / SNS", "Email y SMS")

    Rel(operador, cdn, "Carga SPA", "HTTPS")
    Rel(operador, edge, "API", "HTTPS")
    Rel(edge, api, "Enruta", "HTTPS")
    Rel(api, rds, "Transaccion de venta", "SQL")
    Rel(api, sqs, "Publica VentaRegistrada")
    Rel(sqs, workerPdf, "Consume")
    Rel(workerPdf, s3pdf, "Guarda PDF")
    Rel(workerPdf, sqs, "Publica PdfGenerado")
    Rel(sqs, workerDian, "Consume")
    Rel(workerDian, dian, "HTTPS")
    Rel(workerDian, sqs, "Publica FacturaValidada")
    Rel(sqs, workerNtf, "Consume")
    Rel(workerNtf, ses, "Notifica")
    Rel(api, secrets, "Lee secretos")
```

El diseño AWS conserva PostgreSQL y SQS. No describe el runtime Azure.

---

## Nivel 3 — Componentes

### 3.1 Backend

```mermaid
C4Component
    title Nivel 3 - Backend hexagonal

    Container_Boundary(api, "API REST .NET 10") {
        Component(authEp, "Auth Endpoint", "Entrada", "Login, refresh, logout. Documentado en Swagger")
        Component(shipEp, "Shipments Endpoints", "Entrada", "Cotizar, crear venta, obtener remesa")
        Component(reportEp, "Reports Endpoint", "Entrada", "Grid paginado y filtro por remesa")
        Component(cfgEp, "Parameters Endpoint", "Entrada", "GET tarifas, rangos, topes, IVA, ciudades")
        Component(sec, "JWT Bearer", "Seguridad", "401 si token ausente o invalido")
        Component(ex, "IExceptionHandler", "Middleware", "Wrapper + log Blob y stdout")
        Component(ucAuth, "Casos de uso Auth", "Aplicacion", "Login, refresh rotativo, logout, bloqueo")
        Component(polly, "Polly", "Resiliencia", "Tope por env; login logout refresh")
        Component(ucQuote, "Cotizar", "Aplicacion", "POST solo lectura")
        Component(ucSale, "RegistrarVenta", "Aplicacion", "Recalcula, secuencia, persiste, publica evento")
        Component(ucReport, "ConsultarVentas", "Aplicacion", "Grid")
        Component(dom, "Dominio", "Puro", "Peso proporcional, rangos, IVA AwayFromZero, volumen exacto")
        Component(pUser, "IUsuarioRepository", "Puerto", "Usuario y bloqueo")
        Component(pRefresh, "IRefreshTokenStore", "Puerto", "Familia de refresh hasheados")
        Component(pParam, "IParametrosRepository", "Puerto", "Tarifas vigentes")
        Component(pCity, "ICiudadRepository", "Puerto", "32 capitales")
        Component(pSale, "IVentaRepository", "Puerto", "Specification Ardalis")
        Component(pSeq, "IRemesaSequence", "Puerto", "SEQUENCE SQL Server")
        Component(pJwt, "IJwtTokenService", "Puerto", "HMAC-SHA256")
        Component(pHash, "IPasswordHasher", "Puerto", "PasswordHasher Identity")
        Component(pAudit, "IAuthAuditLog", "Puerto", "Blob JSON Lines")
        Component(pBus, "IEventPublisher", "Puerto", "venta-registrada")
        Component(adEf, "EF Core + Specifications", "Salida", "Unico ORM")
        Component(seed, "Data Seeder", "Infraestructura", "Solo insercion")
    }

    Rel(authEp, ucAuth, "Invoca")
    Rel(shipEp, ucQuote, "Invoca")
    Rel(shipEp, ucSale, "Invoca")
    Rel(reportEp, ucReport, "Invoca")
    Rel(cfgEp, pParam, "Lee")
    Rel(ucAuth, pUser, "Consulta")
    Rel(ucAuth, pHash, "Verifica")
    Rel(ucAuth, pRefresh, "Rota")
    Rel(ucAuth, pJwt, "Emite")
    Rel(ucSale, dom, "Recalcula")
    Rel(ucSale, pSeq, "Next")
    Rel(ucSale, pSale, "Guarda")
    Rel(ucSale, pBus, "Publica")
    Rel(adEf, pSale, "Implementa")
    Rel(seed, adEf, "Inserta si no existe")
    Rel(ex, shipEp, "Traduce excepciones")
```

### 3.2 Frontend

```mermaid
C4Component
    title Nivel 3 - Frontend Angular

    Container_Boundary(spa, "Frontend Angular 22+") {
        Component(login, "Login", "Standalone", "Credenciales")
        Component(blocked, "Usuario bloqueado", "Standalone", "/usuario-bloqueado")
        Component(adm, "Admision", "Standalone", "Remitente, destinatario, paquete")
        Component(liq, "Liquidacion", "Signals", "Muestra resultado de cotizacion")
        Component(docs, "Documentos", "Standalone", "HTML + window.print")
        Component(rep, "Reporte", "Standalone", "Grid, paginacion, filtro remesa")
        Component(shell, "Shell Desktop First", "Standalone", "Layout >= 1280")
        Component(authState, "AuthSignalsStore", "Signals", "Access en memoria")
        Component(saleState, "AdmisionSignalsStore", "Signals", "Formulario y ultima cotizacion")
        Component(unwrap, "ResponseUnwrapInterceptor", "HTTP", "succeeded, httpCode, data, errors")
        Component(intc, "authInterceptor", "HTTP", "Bearer")
        Component(err, "errorInterceptor", "HTTP", "Retry env; 401 un refresh; 403 USER_BLOCKED")
        Component(guard, "authGuard", "CanActivateFn", "Rutas internas")
        Component(qp, "Query params", "Router", "preserve")
    }

    Rel(shell, login, "Publica")
    Rel(shell, blocked, "Bloqueo")
    Rel(shell, adm, "Protegida")
    Rel(shell, rep, "Protegida")
    Rel(err, blocked, "403 USER_BLOCKED")
    Rel(adm, saleState, "Signals")
    Rel(liq, saleState, "Muestra cotizacion")
    Rel(guard, authState, "Sesion")
```

---

## Nivel 4 — Código

```mermaid
classDiagram
    direction TB
    class Money {
        +decimal Amount
        +Money Round2AwayFromZero()
    }
    class PackageDimensions {
        +decimal LengthM
        +decimal WidthM
        +decimal HeightM
        +decimal VolumeM3()
    }
    class SettlementService {
        +Settlement Settle(...)
    }
    class ShipmentSale {
        +long RemittanceNumber
        +DateTime SoldAtUtc
    }
    class RegisterSaleUseCase {
        +ShipmentSale Execute(...)
    }
    class IVentaRepository {
        <<interface>>
        +Save()
        +List(spec)
    }
    SettlementService --> Money
    SettlementService --> PackageDimensions
    RegisterSaleUseCase --> SettlementService
    RegisterSaleUseCase --> IVentaRepository
    ShipmentSale --> Money
```

Flujo de venta: JWT → DTO 400 → cotizar/recalcular → 422 si tope → SEQUENCE → persistir → publicar `venta-registrada` → 201 con remesa. Un rechazo no pide consecutivo.

---

## Modelo entidad-relación (RT-ER)

Los logs de sesión **no** son tablas: viven en Blob. El bloqueo sí es estado de `Usuarios`.

```mermaid
erDiagram
    USUARIOS ||--o{ REFRESH_TOKENS : posee
    USUARIOS ||--o{ VENTAS : registra
    CIUDADES ||--o{ VENTAS : origen
    CIUDADES ||--o{ VENTAS : destino
    PARAMETROS ||--o{ RANGOS_VALOR_DECLARADO : agrupa
    VENTAS ||--|| LIQUIDACIONES : tiene
    REMESA_SECUENCIA ||--o{ VENTAS : numera

    USUARIOS {
        uniqueidentifier Id PK
        nvarchar UserName UK
        nvarchar PasswordHash
        bit IsBlocked
        datetime2 BlockedAtUtc
        int FailedLoginCount
        datetime2 FailedWindowStartUtc
    }

    REFRESH_TOKENS {
        uniqueidentifier Id PK
        uniqueidentifier UsuarioId FK
        nvarchar TokenHash
        uniqueidentifier FamilyId
        datetime2 ExpiresAtUtc
        datetime2 RevokedAtUtc
        uniqueidentifier ReplacedById
    }

    CIUDADES {
        nvarchar Codigo PK
        nvarchar Nombre
        nvarchar Departamento
    }

    PARAMETROS {
        nvarchar Clave PK
        decimal Valor
        datetime2 UpdatedAtUtc
    }

    RANGOS_VALOR_DECLARADO {
        int Id PK
        decimal MinExclusive
        decimal MaxInclusive
        decimal Rate
    }

    REMESA_SECUENCIA {
        int Id PK
        bigint NextValue
    }

    VENTAS {
        uniqueidentifier Id PK
        bigint RemittanceNumber UK
        uniqueidentifier UsuarioId FK
        nvarchar OrigenCiudadCodigo FK
        nvarchar DestinoCiudadCodigo FK
        nvarchar RemitenteJson
        nvarchar DestinatarioJson
        decimal LargoM
        decimal AnchoM
        decimal AltoM
        decimal VolumenM3
        decimal PesoKg
        decimal ValorDeclarado
        datetime2 SoldAtUtc
    }

    LIQUIDACIONES {
        uniqueidentifier VentaId PK_FK
        decimal ValorBruto
        decimal PorcentajeDeclarado
        decimal CargoDeclarado
        decimal Subtotal
        decimal Iva
        decimal Total
    }
```

`REMESA_SECUENCIA` puede sustituirse por `CREATE SEQUENCE RemesaSeq START WITH 1000001`. El ER muestra el concepto de consecutivo atómico. `RemitenteJson` / `DestinatarioJson` guardan el snapshot de la parte; se pueden normalizar a tabla `PARTES` sin cambiar el dominio.

---

## Diagrama de la saga (RT-SG)

### Saga de runtime Azure (coreografía, T-05 A / T-06 A)

```mermaid
flowchart TD
    A[POST venta] --> B[Dominio recalcula y persiste]
    B --> C[API publica venta-registrada]
    C --> D[HTTP 201 con remesa]
    C --> E[Sub pdf]
    C --> F[Sub auditoria]
    E --> G[Worker PDF genera PDF y guarda Blob versionado]
    G --> H[Publica pdf-generado]
    H --> I[Sub dian]
    I --> J{Stub DIAN ok?}
    J -->|Si| K[Publica factura-validada]
    J -->|No reintentable| L[DLQ dian]
    J -->|Transitorio| I
    K --> M[Sub notificacion]
    M --> N[Stub email/SMS]
    F --> O[Registro de auditoria de saga]
    L --> P[Alarma Insights]
```

La venta **no espera** PDF, DIAN ni notificación. Idempotencia: `remesa + etapa`.

### Saga de diseño AWS (Anexo 2)

```mermaid
flowchart LR
    API[API Fargate] -->|VentaRegistrada| Q1[SQS venta-registrada]
    Q1 --> PDF[Worker PDF]
    PDF --> S3[S3 PDF KMS]
    PDF -->|PdfGenerado| Q2[SQS pdf-generado]
    Q2 --> DIAN[Worker DIAN]
    DIAN -->|FacturaValidada| Q3[SQS factura-validada]
    Q3 --> NTF[Worker Notify]
    Q1 --> DLQ[DLQ]
    Q2 --> DLQ
    Q3 --> DLQ
```

---

## Diagrama AWS único (Anexo 2)

```mermaid
flowchart LR
    subgraph users [Usuarios]
        OP[Operador Angular]
    end
    subgraph edge [Borde]
        R53[Route 53]
        CF[CloudFront]
        WAF[AWS WAF]
        S3SPA[S3 SPA]
        ALB[ALB HTTPS]
    end
    subgraph vpc [VPC]
        API[ECS Fargate API .NET]
        WPDF[Worker PDF]
        WDIAN[Worker DIAN]
        WNTF[Worker Notify]
        RDS[(RDS PostgreSQL Multi-AZ)]
        PROXY[RDS Proxy]
    end
    subgraph async [Desacoplo]
        Q1[SQS venta-registrada]
        Q2[SQS pdf-generado]
        Q3[SQS factura-validada]
        DLQ[DLQ]
    end
    subgraph data [Custodia]
        S3PDF[S3 PDF KMS]
        SM[Secrets Manager]
    end
    OP --> CF --> S3SPA
    OP --> WAF --> ALB --> API
    API --> PROXY --> RDS
    API --> Q1 --> WPDF --> S3PDF
    WPDF --> Q2 --> WDIAN
    WDIAN --> Q3 --> WNTF
    Q1 --> DLQ
    Q2 --> DLQ
    Q3 --> DLQ
    API --> SM
```

1. Síncrono < 500 ms: API persiste y publica; no espera PDF ni DIAN.
2. Asíncrono: PDF → DIAN → notificación.
3. Fallo DIAN: reintento y DLQ; la remesa no se pierde.
4. Runtime Azure: nivel 2b. Este diagrama cumple F3 (T-14 C).
