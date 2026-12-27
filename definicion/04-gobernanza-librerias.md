# 04 — Gobernanza de librerías y licenciamiento

**Estado:** Cerrado con la ronda. P-04 A: solo EF Core. P-06 A: Coverlet 90%.  
**Regla no negociable de esta formalización:** ninguna dependencia con restricción comercial o de pago en producción.  
**Fecha de verificación de licencias:** 26 de diciembre de 2026. Antes de implementar hay que releer la licencia de la versión exacta que se instale.

---

## 1. Política

1. Solo se aceptan licencias permisivas OSI o equivalentes para uso comercial sin pago: MIT, Apache-2.0, BSD, PostgreSQL License.
2. Queda prohibido introducir en producción:
   - paquetes cuya versión actual exija licencia comercial;
   - dual-license con copyleft recíproco si la alternativa permisiva ya no es la versión mantenida, salvo decisión explícita;
   - source-available con tope de ingresos.
3. **MediatR ≥ 13.0.0** y **AutoMapper ≥ 15.0.0** no se usan. Desde el 2 de julio de 2025 son dual RPL-1.5 / licencia comercial Lucky Penny. RPL-1.5 no es una licencia permisiva. Las versiones anteriores siguen Apache/MIT, pero quedan sin soporte del autor.
4. **FluentAssertions ≥ 8** no se usa: uso comercial de pago (Xceed).
5. **QuestPDF** no se usa: Community License v3 (6 de julio de 2026) no es OSI; excluye entidades por encima de USD 1M de ingresos, sector público y cotizadas.
6. Preferir APIs nativas del stack (.NET DI, Angular Signals, `HttpClient`) antes que un framework extra.
7. Cada paquete nuevo se registra en este inventario con licencia, mantenimiento y riesgo.

---

## 2. Inventario propuesto — Backend .NET 10

| Paquete | Uso | Licencia | Mantenimiento | Riesgo | Decisión |
| --- | --- | --- | --- | --- | --- |
| `Microsoft.AspNetCore.*` / runtime .NET 10 | API, DI, JWT Bearer, `IExceptionHandler` | MIT | Microsoft, alto | Bajo | Usar |
| `Microsoft.EntityFrameworkCore` | Adaptador de persistencia | MIT | Microsoft, alto | Bajo | Usar (P-04 A) |
| `Npgsql.EntityFrameworkCore.PostgreSQL` | Provider PostgreSQL | PostgreSQL License (permisiva) | Comunidad Npgsql, alto | Bajo | No usar: P-05 eligió SQL Server |
| `Microsoft.EntityFrameworkCore.SqlServer` | Provider SQL Server | MIT | Microsoft, alto | Medio: licencia del motor SQL Server, no del provider | Usar (P-05 B) |
| `Microsoft.Extensions.Diagnostics.HealthChecks` | Health checks oficiales (`AddHealthChecks`, `HealthCheckService`) | MIT | Microsoft, shared framework .NET 10 | Bajo | Usar (framework compartido) |
| `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore` | `AddDbContextCheck` para readiness y reporte agregado | MIT | Microsoft, alto | Bajo | Usar **10.0.16** |
| `Ardalis.Specification` | Specifications de consulta | MIT en **10.0.0** (última MIT). 15.x comercial/community | Alto | Medio si se sube a 15.x | Usar **10.0.0**. No subir a 15 sin revisar licencia |
| `Ardalis.Specification.EntityFrameworkCore` | Evaluador EF | MIT en la línea 10.x | Alto | Medio igual que el core | Usar la versión alineada a 10.0.0 |
| `Dapper` | Micro-ORM | Apache-2.0 | Alto | Bajo | No usar (P-04 A) |
| `FluentValidation` | Validación de DTOs | Apache-2.0 | Alto; FV 12 soporta .NET 10 | Bajo | Usar. No usar `FluentValidation.AspNetCore` (deprecado) |
| `Mapster` | Mapeo DTO ↔ comando/dominio | MIT | Alto | Bajo | Usar **10.0.16** (estable al 22-dic-2026). Compatible con .NET 10 |
| `Mapster.DependencyInjection` | Registro de Mapster en DI | MIT | Alto | Bajo | Usar **10.0.16**, alineado a Mapster |
| `Swashbuckle.AspNetCore` o `Microsoft.AspNetCore.OpenApi` | Swagger / OpenAPI | MIT | Alto | Bajo | Usar uno; Swashbuckle si se necesita UI clásica con Bearer. Cada endpoint debe documentarse para que Swagger muestre esa documentación |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | Validación JWT | MIT | Microsoft | Bajo | Usar |
| `Microsoft.Extensions.Identity.Core` (`PasswordHasher<T>`) | Hash de contraseña | MIT | Microsoft, alto | Bajo | Usar (P-19 A). No BCrypt ni Argon2. Evitar MD5/SHA256 plano |
| `Serilog.AspNetCore` | Logs estructurados | Apache-2.0 | Alto | Bajo | Recomendado para RNF-03 |
| `Polly` / `Polly.Core` | Limitar reintentos (P-33) | BSD-3-Clause | Alto | Medio: OSMF desde 16-nov-2026 solo en el próximo major y solo con referencia directa | Usar. Alternativa MIT: `Microsoft.Extensions.Http.Resilience` (Polly transitivo, sin OSMF) |
| `Microsoft.Extensions.Http.Resilience` | Resilience HTTP sobre Polly | MIT | Microsoft, alto | Bajo | Usar en API. Topes desde env obligatorias |
| `NUnit` | Pruebas backend | MIT | Alto | Bajo | Usar la estable más reciente (5.0.0). Aserciones con `Assert.That` |
| `NUnit3TestAdapter` + `Microsoft.NET.Test.Sdk` | Runner | MIT | Alto | Bajo | Usar con NUnit |
| `coverlet.collector` | Cobertura | MIT | Alto | Bajo | Usar. Umbral 90% (P-06 A) |
| `Moq` o `NSubstitute` | Dobles de puertos | BSD-3-Clause / BSD | Alto | Bajo | Uno solo. Preferible fakes manuales en dominio |
| `MediatR` ≥ 13 | Mediador | RPL-1.5 o comercial | Comercial | **Alto — prohibido** | No usar |
| `MediatR` ≤ 12.5 | Mediador legado | Apache-2.0 | Sin soporte del autor | Medio | No usar; abstracción propia |
| `AutoMapper` ≥ 15 | Mapeo | RPL-1.5 o comercial | Comercial | **Alto — prohibido** | No usar. Sustituto: Mapster (MIT) |
| `FluentAssertions` ≥ 8 | Asserts | Comercial / community no comercial | Comercial | **Alto — prohibido** | No usar. Asserts nativos de NUnit |
| `QuestPDF` | PDF | Source-available con tope de ingresos | Comercial | **Alto — prohibido** | No usar. Impresión HTML local; PDF AWS con otra opción permisiva si se implementara |
| `MassTransit` versiones comerciales recientes | Bus | Verificar: hubo cambio de licencia | Variable | Alto | No usar en la prueba local. Anexo 2 usa SQS, no un bus .NET obligatorio |

### Alternativa a MediatR (ADR-008)

Casos de uso como interfaces propias, registradas en DI:

```csharp
public interface IUseCase<in TRequest, TResponse>
{
    Task<TResponse> ExecuteAsync(TRequest request, CancellationToken ct);
}
```

Pros: cero licencia, hexagonal más explícito, menos magia.  
Contras: no hay pipeline behaviors listos (se pueden añadir filtros ASP.NET o decoradores).  
Recomendación: esta abstracción mínima. El ejercicio no necesita un bus in-process.

---

## 3. Inventario propuesto — Frontend Angular 22+

| Paquete | Uso | Licencia | Mantenimiento | Riesgo | Decisión |
| --- | --- | --- | --- | --- | --- |
| `@angular/*` 22+ | Framework, router, forms, HTTP | MIT | Google, alto | Bajo | Usar |
| `rxjs` | Interop HTTP; Signals como estado principal | Apache-2.0 | Alto | Bajo | Usar lo que Angular ya trae |
| `typescript` | Lenguaje | Apache-2.0 | Alto | Bajo | Usar |
| Angular CLI / build | Tooling | MIT | Alto | Bajo | Usar |
| `zone.js` | Solo si el proyecto no queda zoneless | MIT | Alto | Bajo | Según default de Angular 22; no añadir de más |
| Karma/Jasmine **o** runner por defecto de Angular 22 | Pruebas unitarias | MIT | Verificar default de v22 al implementar | Bajo | Usar el runner oficial del CLI, no un stack paralelo |
| `@ngrx/signals` o NgRx Store | Estado global | MIT | Alto | Medio: peso extra | **No usar** salvo que Signals propios se queden cortos. F2 exige Signals nativos |
| Angular Material / CDK | UI | MIT | Alto | Bajo | Opcional. Desktop First se puede hacer con CSS propio |
| Librerías de grid comerciales (ag-Grid Enterprise, Kendo, DevExtreme) | Grid | Comercial | — | **Alto — prohibido** | Grid HTML/CDK propio. HU-05 no pide un grid enterprise |
| `jwt-decode` | Leer claims en cliente | MIT | Medio | Bajo | Opcional; no sustituye validar expiración con cuidado |

---

## 4. Infraestructura y calidad

| Pieza | Licencia | Riesgo | Decisión |
| --- | --- | --- | --- |
| SQL Server | Microsoft; Developer/Express según README | Medio | Confirmado (P-05 B) |
| SQL Server Express / Developer | Microsoft, restricciones de edición | Medio | Documentar edición en README |
| Docker Engine / Compose | Apache-2.0 (Engine) | Bajo | Usar (P-07 A) |
| nginx (imagen SPA) | BSD-2-Clause | Bajo | Servir Angular en contenedor |
| Git | GPL (herramienta, no se distribuye en el producto) | Bajo | Usar |
| Draw.io / Mermaid | Apache / MIT según herramienta | Bajo | Diagramas |

---

## 5. Librerías explícitamente descartadas

| Librería | Motivo |
| --- | --- |
| MediatR 13+ | Licencia comercial o RPL-1.5 |
| AutoMapper (cualquier versión) | 15+ es comercial o RPL-1.5. El usuario pidió Mapster |
| FluentAssertions 8+ | Comercial para uso de empresa |
| QuestPDF | No OSI; tope de ingresos y exclusiones |
| iText AGPL | Copyleft fuerte; riesgo de distribución |
| Grids comerciales | Pago en producción |
| IdentityServer / Duende IdentityServer | Duende es comercial en producción | JWT propio basta para F2 |

---

## 6. Controles de cumplimiento

1. `dotnet list package` y `npm ls` en el README o en CI, con revisión de licencia.
2. Prohibido `PackageReference` a MediatR, AutoMapper, FluentAssertions ≥ 8 o QuestPDF. El mapeo usa Mapster.
3. Si un transitivo arrastra una licencia dudosa, se bloquea el merge hasta sustituirlo.
4. El inventario se actualiza en el mismo PR que agregue un paquete.

---

## 7. Relación con ADR

- ADR-008: casos de uso sin MediatR comercial.
- ADR-020: mapeo de DTOs con Mapster, no AutoMapper.
- ADR-007: impresión sin QuestPDF.
- ADR-002: EF Core / Dapper y motor, todos con providers permisivos.
- ADR-010: NUnit + Coverlet, asserts nativos.
