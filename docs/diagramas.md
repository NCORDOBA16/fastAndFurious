# Diagramas de revisión (Mermaid)

Alineados al código y al inventario del 27-dic-2026. Los C4 de formalización siguen en [`definicion/03-arquitectura-c4.md`](../definicion/03-arquitectura-c4.md). Aquí se corrige lo que el runtime real no cumple: la API **no** publica a Service Bus; el publicador registrado es `LocalEventPublisher`.

## 1. Contexto

```mermaid
C4Context
    title Contexto - FastAndFurious

    Person(operador, "Operador", "Unico usuario sembrado. Admision y reporte")
    Person(revisor, "Lider tecnico / evaluador", "Cambia parametros en SQL y revisa health, Swagger, tests")

    System(spa, "SPA Angular 22", "Standalone, Signals, UI en espanol")
    System(api, "API .NET 10", "JWT, liquidacion, remesa, Response Pattern")
    SystemDb(sql, "SQL Server / Azure SQL", "Usuarios, refresh, ciudades, parametros, ventas")

    System_Ext(dian, "Stub DIAN local", "Dentro del proceso API, no un proveedor real")
    System_Ext(busAzure, "Service Bus Azure", "Aprovisionado. La API actual no lo usa")

    Rel(operador, spa, "HTTPS o HTTP local")
    Rel(spa, api, "Bearer + cookie refresh")
    Rel(api, sql, "EF Core")
    Rel(revisor, sql, "UPDATE de tarifas")
    Rel(api, dian, "Saga local en proceso")
    Rel(api, busAzure, "No cableado en codigo")
```

## 2. Contenedores locales (SPA y API separados)

```mermaid
flowchart LR
    OP[Operador :4200]
    subgraph compose [docker-compose.yml]
        SPA["fastandfurious-spa\nnginx :80"]
        API["fastandfurious-api\nKestrel :8080"]
        SQL["fastandfurious-sqlserver\n:1433"]
    end
    OP --> SPA
    SPA -->|"/api /health /swagger"| API
    API -->|"EF Core, cadena descifrada"| SQL
```

En `ng serve`, el proxy de Angular reenvía `/api` y `/health` a `http://localhost:5080`. Swagger se abre en el puerto 5080.

## 3. Contenedores Azure (verificado)

SPA y API quedan en FQDN distintos. nginx del SPA **deja de** hacer proxy a `api:8080` cuando `API_BASE_URL` no está vacío (`frontend/docker/40-runtime-config.sh`).

```mermaid
flowchart TB
    OP[Navegador]
    SPA["ca-faf-demo-spa\nspa:demo"]
    API["ca-faf-demo-api\napi:demo"]
    SQL["sql-fastandfurious-dev\ncentralus / Basic"]
    ACR["acrfafdemoja4dop2c"]
    SB["sb-faf-demo-ja4dop2c"]
    ST["stfafdemoja4dop2c\nauth-logs + pdfs"]
    W["workers pdf / dian / notificacion / auditoria"]

    OP -->|HTTPS| SPA
    OP -->|HTTPS API_BASE_URL + cookie None| API
    SPA -->|config.json apiBaseUrl| API
    API -->|EF Core| SQL
    ACR --> SPA
    ACR --> API
    ACR --> W
    SB -.->|aprovisionado, API no publica| W
    ST -.->|aprovisionado, API no escribe Blob| W
```

## 4. Backend hexagonal (proyectos reales)

```mermaid
flowchart TB
    subgraph api [FastAndFurious.Api]
        EP[ApiEndpoints / HealthEndpoints]
        JWT[JwtBearer + RefreshCookie]
        EX[ApiExceptionHandler]
        POLLY[AuthRetryPipeline]
    end
    subgraph app [FastAndFurious.Application]
        UC[IUseCase]
        VAL[FluentValidation]
        MAP[Mapster]
        PORTS[Puertos]
    end
    subgraph dom [FastAndFurious.Domain]
        SET[SettlementService]
        ENT[Entidades y VOs]
    end
    subgraph inf [FastAndFurious.Infrastructure]
        EF[FastAndFuriousDbContext]
        SPEC[Ardalis Specifications]
        SEQ[RemesaSeq]
        AES[AesGcmConnectionStringProtector]
        SEED[DataSeeder insert-only]
        LOC[LocalEventPublisher + LocalSagaProcessor]
        LOG[AuthAuditLog disco]
    end
    EP --> UC
    UC --> SET
    UC --> PORTS
    PORTS --> EF
    PORTS --> LOC
    POLLY --> UC
    EX --> LOG
    AES --> EF
    SEED --> EF
    SPEC --> EF
    SEQ --> EF
```

`FastAndFurious.Domain.csproj` no tiene paquetes NuGet. Application no referencia Infrastructure. Api referencia Application e Infrastructure y es el composition root (`Program.cs`).

## 5. Autenticación JWT + refresh

```mermaid
sequenceDiagram
    participant SPA
    participant API
    participant DB as SQL Server

    SPA->>API: POST /api/auth/login {userName, password}
    API->>DB: busca Usuario, PasswordHasher.Verify
    alt 5 fallos / 15 min
        API-->>SPA: 403 USER_BLOCKED
    else credenciales invalidas
        API-->>SPA: 401
    else ok
        API->>DB: inserta RefreshToken SHA-256, familia nueva, 8 h
        API-->>SPA: 200 data.accessToken 15 min + Set-Cookie refreshToken HttpOnly
    end
    SPA->>SPA: access solo en memoria AuthStore
    SPA->>API: GET /api/... Authorization Bearer
    SPA->>API: POST /api/auth/refresh cookie withCredentials
    API->>DB: rota refresh de un solo uso
    alt reuso de refresh revocado
        API->>DB: revoca FamilyId
        API-->>SPA: 401
    else ok
        API-->>SPA: nuevo access + nueva cookie
    end
    SPA->>API: POST /api/auth/logout Bearer
    API->>DB: revoca refresh
    API-->>SPA: borra cookie
```

Polly (`AuthRetryPipeline`) envuelve login, refresh y logout. Reintenta timeout, `HttpRequestException` y `SqlException`. No reintenta 401/403 de negocio.

Cookie:

- Local / Compose: `COOKIE_SECURE=false`, `COOKIE_SAMESITE=Lax`
- Azure: `COOKIE_SECURE=true`, `COOKIE_SAMESITE=None` (orígenes distintos)

## 6. Arranque, health y seed

```mermaid
flowchart TD
    A[Proceso API] --> B{JWT_* AUTH_RETRY_* AES vars?}
    B -->|faltan| X[InvalidOperationException]
    B -->|ok| C[Descifra CONNECTIONSTRING_CIPHERTEXT]
    C --> D[Espera SQL]
    D --> E[Database.Migrate]
    E --> F[Seed insert-only]
    F --> G[StartupVerifier: migraciones, operador, 32 ciudades, parametros, rangos, RemesaSeq 1000001]
    G --> H[Readiness MarkReady]
    H --> I["/health/ready 200"]
    D -->|falla| Y[MarkFailed y throw]
```

- `/health/live`: check `self`, no consulta SQL.
- `/health/ready`: tags Ready (`database` + `startup`) y `IReadinessState`.
- `/health`: reporte agregado.

## 7. Liquidación y venta

```mermaid
flowchart TD
    Q[POST /api/cotizaciones] --> V[FluentValidation 400]
    V --> D[SettlementService]
    D -->|volumen o valor tope| E422[422]
    D --> R[200 liquidacion solo lectura]
    S[POST /api/ventas] --> V2[Valida y recacula]
    V2 -->|tope| E422
    V2 --> TX[Transaccion]
    TX --> SEQ["NEXT VALUE FOR dbo.RemesaSeq"]
    SEQ --> P[Persiste Venta + Liquidacion]
    P --> PUB[LocalEventPublisher venta-registrada]
    PUB --> C201[201 con remesa]
```

Un rechazo de tope ocurre **antes** de pedir consecutivo. El cliente no envía totales; el body lleva `paquete`.

## 8. Modelo de datos real (migración InitialCreate)

La formalización dibujaba `REMESA_SECUENCIA` como tabla. El código usa `CREATE SEQUENCE dbo.RemesaSeq START WITH 1000001`. Remitente y destinatario van en JSON.

```mermaid
erDiagram
    Usuarios ||--o{ RefreshTokens : posee
    Usuarios ||--o{ Ventas : registra
    Ciudades ||--o{ Ventas : origen
    Ciudades ||--o{ Ventas : destino
    Ventas ||--|| Liquidaciones : tiene

    Usuarios {
        uniqueidentifier Id PK
        nvarchar UserName UK
        nvarchar PasswordHash
        bit IsBlocked
        datetime2 BlockedAtUtc
        int FailedLoginCount
        datetime2 FailedWindowStartUtc
    }
    RefreshTokens {
        uniqueidentifier Id PK
        uniqueidentifier UsuarioId FK
        nvarchar TokenHash UK
        uniqueidentifier FamilyId
        datetime2 ExpiresAtUtc
        datetime2 RevokedAtUtc
        uniqueidentifier ReplacedById
    }
    Ciudades {
        nvarchar Codigo PK
        nvarchar Nombre
        nvarchar Departamento
    }
    Parametros {
        nvarchar Clave PK
        decimal Valor
        datetime2 UpdatedAtUtc
    }
    RangosValorDeclarado {
        int Id PK
        decimal MinExclusive
        decimal MaxInclusive
        decimal Rate
    }
    Ventas {
        uniqueidentifier Id PK
        bigint RemittanceNumber UK
        uniqueidentifier UsuarioId FK
        nvarchar OrigenCiudadCodigo FK
        nvarchar DestinoCiudadCodigo FK
        nvarchar RemitenteJson
        nvarchar DestinatarioJson
        decimal VolumenM3
        decimal PesoKg
        decimal ValorDeclarado
        datetime2 SoldAtUtc
    }
    Liquidaciones {
        uniqueidentifier VentaId PK_FK
        decimal ValorBruto
        decimal CargoDeclarado
        decimal Subtotal
        decimal Iva
        decimal Total
    }
```

`Parametros` y `RangosValorDeclarado` no tienen FK entre sí. El seed inserta ambos.

## 9. Saga: lo declarado vs lo ejecutado

### 9.1 Runtime real del código (local y, hoy, también Azure)

```mermaid
flowchart TD
    A[POST /api/ventas persiste] --> B[LocalEventPublisher stdout JSON]
    B --> C[LocalSagaQueue]
    C --> D[LocalSagaWorker hosted service]
    D --> E[Auditoria stub]
    D --> F[PDF stub archivo saga-data/pdfs]
    F --> G[DIAN stub]
    G --> H[Notificacion stub]
    F -->|SAGA_FORCE_FAIL_STAGE=dian o agota intentos| I[saga-data/dlq]
```

Idempotencia: remesa + etapa (`FileSagaStore`).

### 9.2 Coreografía Azure aprovisionada (infra, no el publicador de la API)

```mermaid
flowchart TD
    API[API] -.->|no implementado en codigo| T1[topic venta-registrada]
    T1 --> PDF[ca-faf-demo-pdf]
    T1 --> AUD[ca-faf-demo-auditoria]
    PDF --> BLOB[Blob pdfs]
    PDF --> T2[topic pdf-generado]
    T2 --> DIAN[ca-faf-demo-dian]
    DIAN --> T3[topic factura-validada]
    T3 --> NTF[ca-faf-demo-notificacion]
```

Las Container Apps worker están Running con imágenes ACR. El código fuente de esas imágenes **no está** en este repositorio.

## 10. Despliegue

```mermaid
flowchart LR
    DEV[Repo local] --> DC[docker compose build]
    DC --> LAPI[localhost:5080]
    DC --> LSPA[localhost:4200]
    DEV --> IMG[docker build api / spa]
    IMG --> ACR[acrfafdemoja4dop2c.azurecr.io]
    ACR --> CA[Container Apps eastus]
    TF[terraform root module] --> RG[rg-faf-demo]
    TF -->|data source| SQL[SQL centralus]
```

Anexo 2 (AWS Fargate, RDS PostgreSQL, SQS) permanece en [`arquitectura-aws-devops/diagrama-aws.md`](../arquitectura-aws-devops/diagrama-aws.md). No describe este runtime.
