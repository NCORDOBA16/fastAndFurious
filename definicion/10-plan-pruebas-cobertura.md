# 10 — Plan de pruebas y cobertura

**Estado:** Definitivo (P-06 A, P-33 A).  
**Umbral:** mínimo **90%** ramas y líneas; deseable 100%.  
**Backend:** NUnit estable más reciente; aserciones solo `Assert.That`.  
**Frontend:** runner oficial del CLI de Angular 22+.

---

## 1. Estrategia backend

- Dominio sin BD: `SettlementService`, volumen, rangos, peso proporcional, AwayFromZero.
- Casos de uso con fakes de puertos.
- Adaptadores EF: tests de seeding que no pisan, SEQUENCE y specification del grid.
- API: wrapper, 400/401/403/404/422, Swagger schema, refresh/rotación.
- Dobles solo en puertos. Preferir fakes manuales. Moq o NSubstitute: uno solo si hace falta.

### Casos obligatorios al 100%

| Caso | Esperado |
| --- | --- |
| 4 kg, valor 80.000 | bruto 45.000; cargo 450; IVA 8.635,50; total 54.085,50 |
| 8 kg, valor 600.000 | bruto 51.000; cargo 1.275; IVA 9.932,25; total 62.207,25 |
| 15 kg, valor 1.200.000 | bruto 65.000; cargo 2.600; IVA 12.844,00; total 80.444,00 |
| 5.1 kg | bruto 45.200 antes de recargo |
| Valor 1.500.000 | permitido |
| Valor 1.500.001 | 422 |
| Volumen 1.2 | permitido |
| Volumen 1.21 | 422 |
| Peso 5.0 | tarifa base |
| Sin JWT | 401 |
| Usuario bloqueado | 403 USER_BLOCKED |
| Seeding tras cambio en BD | no pisa |
| Venta rechazada | no consume 1000001 |

---

## 2. Estrategia frontend

- Login, bloqueo, guards, unwrap, preserve query params.
- Validadores de documento, teléfono, dirección, decimales.
- Signals de admisión y llamada a cotización.
- Grid: paginación, filtro, columnas fecha/total.
- Impresión: la vista lee la venta persistida.

---

## 3. Cobertura y auditoría

1. Backend: `coverlet.collector` + umbral 90% ramas y líneas. El comando falla si no llega.
2. Frontend: coverage del builder oficial, mismo umbral.
3. Docker/CI ejecuta ambos y publica el reporte.
4. Los casos de la tabla anterior se marcan como `[Category("Oficial")]` y deben pasar aunque el global sea 90%.

Comandos de referencia (al implementar):

```text
dotnet test --collect:"XPlat Code Coverage"
# fallar si line/branch < 90
ng test --no-watch --code-coverage
```

---

## 4. Pruebas no unitarias mínimas de humo

- Compose up: login → cotizar → vender → imprimir → reporte.
- Reinicio tras editar IVA en SQL Server.
- Swagger con `SWAGGER_ENABLED=true` y Bearer.
- Usuario bloqueado redirigido.

No sustituyen el 90% unitario.
