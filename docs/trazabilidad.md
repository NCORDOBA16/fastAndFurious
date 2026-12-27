# Trazabilidad — requisitos, código, tests, verificación

Fuente de requisitos: [`definicion/02-requerimientos-formalizados.md`](../definicion/02-requerimientos-formalizados.md), HU [`08`](../definicion/08-historias-usuario.md), HT [`09`](../definicion/09-historias-tecnicas.md), plan [`10`](../definicion/10-plan-pruebas-cobertura.md).

Estado: **Cumple**, **Parcial**, **No cableado**. Un líder técnico debe poder ir del RF al archivo y al comando.

## RF funcionales

| ID | Criterio clave | Código | Tests | Cómo verificar | Estado |
| --- | --- | --- | --- | --- | --- |
| RF-01 | JWT 15 min, refresh cookie 8 h, un solo uso, familia, Polly, hash Identity | `LoginUseCase`, `RefreshUseCase`, `LogoutUseCase`, `JwtTokenService`, `RefreshCookie`, `AuthRetryPipeline`, `AuthApi` (`withCredentials`) | `AuthAndSaleUseCaseTests`, `ApiContractTests` | Login UI; cookie `refreshToken`; refresh rota; logout | Cumple. Cookie Azure `None`+`Secure` (orígenes distintos, precisión de cierre P-18b). |
| RF-02 | 401 sin Bearer; Swagger por `SWAGGER_ENABLED` default false; endpoints documentados | `Program.cs`, `ApiEndpoints`, `HealthEndpoints` | `ApiContractTests.BusinessEndpoint_WithoutJwt_Returns401Wrapped` (`Oficial`), `Swagger_WhenEnabled_IsReachable` | GET `/api/ciudades` sin token; Swagger on/off | Cumple |
| RF-03 | Seed insert-only; primera remesa 1000001 | `DataSeeder`, `StartupVerifier`, migración `RemesaSeq` | `SeederTests` (`Oficial`) | UPDATE IVA + reinicio | Cumple |
| RF-04 | 32 capitales, Bogotá una vez, origen=destino permitido | `SeedCatalog.Ciudades`, `GET /api/ciudades` | seed/startup | Contar combo UI | Cumple |
| RF-05 | Validación documento, nombres, dirección, teléfono; UI y API | `field-validators.ts`, `Validators.cs` | specs de validadores, tests API | Casos inválidos → 400 | Cumple en código; muestrear 2–3 reglas en UI |
| RF-06 | Volumen exacto `<= 1.2`; valor entero; tope 1.500.000 | `PackageDimensions`, `SettlementService` | `SettlementServiceTests` (`Oficial`) | 1.2 ok; 1.21 / 1500001 → 422 | Cumple |
| RF-07 | Peso: base hasta 5 kg; 5.1 → 45200; oficiales 4/8/15 | `SettlementService.CalculateGross` | `SettlementServiceTests` (`Oficial`) | Cotizar 4 kg | Cumple |
| RF-08 | Rangos inclusivos en el hasta | `SeedCatalog.Rangos`, `ResolveRange` | dominio | 100000 → 1 % | Cumple |
| RF-09 | IVA, AwayFromZero, persistir redondeado | `Money.Round2AwayFromZero`, `Liquidacion` | oficiales | Totales 54085.50 / 62207.25 / 80444.00 | Cumple |
| RF-10 | Signals + POST cotización debounce; GET parámetros | `admision-store.ts`, `GET /api/parametros` | `admision-store.spec.ts` | Cambiar peso y ver liquidación | Cumple |
| RF-11 | Recalcula; SEQUENCE en transacción; rechazo no consume | `RegistrarVentaUseCase`, `RemesaSequence` | `AuthAndSaleUseCaseTests` (`Oficial` rechazo) | 422 y luego venta: el número no salta por el rechazo | Cumple |
| RF-12/13 | HTML + `window.print`; factura = remesa; reimpresión persistida | `documento-impresion`, `GET /api/ventas/{id}` | specs de impresión | Imprimir y reimprimir desde reporte | Cumple |
| RF-14 | Grid, fecha Bogotá, total, paginación, filtro remesa | `ListarVentasUseCase`, `VentasReportSpec`, `reporte` | specs reporte | Filtrar remesa | Cumple. `GET /api/ventas/{id}` existe para reimpresión; P-28 pedía no añadir consulta puntual extra de negocio. Es un GET de soporte a impresión. |
| RF-15 | Tarifas en BD; GET autenticado; seed no pisa | `Parametros`, `ListarParametrosUseCase` | seeder | Escenario IVA | Cumple |
| RF-16 | 400/422/404/403; wrapper; interceptor | `ApiExceptionHandler`, `unwrap-interceptor`, `error-interceptor` | contrato API, specs HTTP | Forzar 400 y 422 | Cumple. `AddProblemDetails()` está registrado; el handler escribe el wrapper. Un 500 no controlado fuera del handler podría filtrar ProblemDetails: revisar. |
| RF-17 | JSON Lines auth, UTC, IP, stdout + archivo; Blob 90 días | `AuthAuditLog` escribe **disco** `auth-logs/` | cobertura parcial | Ver stdout tras login | **Parcial.** Formato y stdout sí. Blob y lifecycle 90 días **no** en código. |
| RF-18 | 5 fallos / 15 min; 403; `/usuario-bloqueado` | `LoginUseCase`, `Usuario`, guard/interceptor | use case / API | 5 fallos | Cumple |
| RF-19 | Publicar `venta-registrada`; coreografía; PDF Blob; DLQ; idempotencia | Local: `LocalEventPublisher`, `LocalSagaProcessor`. Azure Service Bus **no** usado por la API | `LocalSagaProcessorTests` | Venta + stdout + PDF local | **Parcial.** Demo local sí. Runtime Azure de HT-09 / ADR-013 **no** está cableado en la API. Workers en Azure: código no está en el repo. |

## Historias de usuario

| HU | Verificar | Estado |
| --- | --- | --- |
| HU-01 | Login, refresh, logout, bloqueo, Polly, README con credenciales | Cumple |
| HU-02 | Captura, 32 ciudades, query params | Cumple |
| HU-03 | Liquidación visible, 3 oficiales, tope bloquea confirmar | Cumple |
| HU-04 | Remesa, impresión, evento sin esperar PDF | Cumple en local; evento Azure no |
| HU-05 | Grid, 401 sin JWT, reimpresión | Cumple |
| HU-06 | Expulsión por bloqueo | Cumple |
| HU-07 | Parametrización en vivo | Cumple |

## Historias técnicas

| HT | Evidencia | Estado |
| --- | --- | --- |
| HT-01 Hexagonal | 4 proyectos; Domain sin paquetes; `IUseCase`; Mapster 10.0.16 | Cumple |
| HT-02 Persistencia | EF SQL Server, migraciones, Ardalis 10.0.0, SEQUENCE | Cumple |
| HT-03 JWT | HMAC, cookie, familia, bloqueo | Cumple |
| HT-04 Pattern / Swagger | Wrapper, `IExceptionHandler`, `SWAGGER_ENABLED` | Cumple |
| HT-05 Angular | Standalone, Signals, unwrap, preserve, Bogotá | Cumple |
| HT-06 Polly env | `AUTH_RETRY_*` obligatorias en API | Cumple en API. SPA: valores compilados, no env. |
| HT-07 Logs Blob | Storage creado; código escribe disco | **Parcial** |
| HT-08 Docker | Dockerfile API y SPA, Compose, healthchecks | Cumple |
| HT-09 Saga Service Bus | Topics y workers Azure existen; API usa adaptador local | **Parcial** |
| HT-10 Terraform | Root module, SQL reutilizada, state local. Apply **sí** ocurrió pese a T-11 | Cumple el código; el “no aplicar” de formalización quedó atrás |
| HT-11 90 % | Coverlet script + umbral Angular | Cumple en local. Sin CI en repo. |

## Casos oficiales (`Category=Oficial`)

Deben pasar al 100 %:

```powershell
cd backend
dotnet test FastAndFurious.slnx --filter Category=Oficial
```

| Caso del plan | Dónde está marcado Oficial |
| --- | --- |
| 4 / 8 / 15 kg y 5.1 kg, topes, volumen | `SettlementServiceTests` |
| Sin JWT → 401 | `ApiContractTests.BusinessEndpoint_WithoutJwt_Returns401Wrapped` |
| Valor 1.500.001 → 422 | `ApiContractTests.Quote_DeclaredValue1500001_Returns422` |
| Usuario bloqueado, seeding, rechazo sin 1000001 | `AuthAndSaleUseCaseTests`, `SeederTests` |

Cruce fino: abra cada `[Category("Oficial")]` y mapéelo a la tabla de `10`. Si un caso del plan no tiene Oficial, anótelo en el checklist.

## RT / RNF rápidos

| ID | Estado |
| --- | --- |
| RT-01 a RT-06, RT-08 | Cumple según código |
| RT-07 90 % + README | Tests sí; README ahora apunta a este paquete |
| RT-09 ER y saga Mermaid | `definicion/03` + [diagramas.md](diagramas.md) (saga real vs Azure) |
| RNF-02 secretos fuera del repo | AES sí; `.env.example` y `launchSettings.json` traen demo |
| RNF-05 tests en Docker | Compose no corre tests |
| Anexo 2 | `arquitectura-aws-devops/` diseño |

## Endpoints estables

| Método | Ruta | Auth |
| --- | --- | --- |
| POST | `/api/auth/login` | Anónimo |
| POST | `/api/auth/refresh` | Anónimo (cookie) |
| POST | `/api/auth/logout` | Bearer |
| GET | `/api/ciudades` | Bearer |
| GET | `/api/parametros` | Bearer |
| POST | `/api/cotizaciones` | Bearer |
| POST | `/api/ventas` | Bearer |
| GET | `/api/ventas` | Bearer |
| GET | `/api/ventas/{id}` | Bearer |
| GET | `/health/live` `/health/ready` `/health` | Anónimo |
