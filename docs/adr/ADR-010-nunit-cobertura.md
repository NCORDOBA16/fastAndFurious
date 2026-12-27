# ADR-010 — NUnit y cobertura 90 %

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-010, P-06 A, RT-07, RNF-06, HT-11

## Contexto

La prueba exige tests y umbral alto. FluentAssertions ≥ 8 está vetado.

## Decisión

- Backend: NUnit 5, adaptador NUnit3TestAdapter, aserciones **solo** `Assert.That`.
- Coverlet Cobertura; `scripts/check-backend-coverage.ps1` falla bajo 90 % líneas y ramas.
- Casos oficiales: `[Category("Oficial")]`, deben pasar al 100 %.
- Frontend: runner oficial Angular (`ng test`), umbral 90 % en `angular.json`.
- Dobles: fakes manuales en `Fakes/Fakes.cs`.

## Alternativas rechazadas

- **xUnit / MSTest:** la skill y P-06 cierran NUnit.
- **FluentAssertions 8+:** licencia comercial.
- **Umbral solo de líneas:** la ronda pide ramas también.
- **Bajar el 90 %:** no cerrado.

## Consecuencias

- Tests de API necesitan SQL Server local.
- Hay fixtures `Coverage*` orientados a ramas: el revisor debe juzgar calidad, no solo el porcentaje.
- No hay CI en el repo: el umbral no se enforce en un PR automático.
- Compose no corre la suite.

## Evidencia

- `FastAndFurious.Tests.csproj`
- `coverlet.runsettings`
- `scripts/check-backend-coverage.ps1`
- `frontend/angular.json` `coverageThresholds`
- Búsqueda de `Assert.AreEqual` / `Assert.IsTrue`: sin coincidencias en tests

## Cómo desafiar

`dotnet test --filter Category=Oficial` y el script de cobertura. Abrir un `CoverageGapTests` y leer aserciones.
