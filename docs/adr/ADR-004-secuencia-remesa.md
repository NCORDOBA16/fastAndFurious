# ADR-004 — Consecutivo de remesa con SEQUENCE

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-004, P-30 A, RF-11

## Contexto

La primera venta persistida debe ser 1000001. Un rechazo de negocio no consume número. Hace falta atomicidad concurrente.

## Decisión

Migración: `CREATE SEQUENCE dbo.RemesaSeq START WITH 1000001`.  
`RemesaSequence.NextAsync` ejecuta `SELECT NEXT VALUE FOR dbo.RemesaSeq` sobre la transacción actual de EF.  
`RegistrarVentaUseCase` liquida **antes** de abrir la transacción que pide el consecutivo. Un 422 de tope no llama a `NextAsync`.

Índice único en `Ventas.RemittanceNumber`.

## Alternativas rechazadas

- **MAX+1 en tabla:** carrera bajo concurrencia.
- **IDENTITY de la PK:** no empieza en 1000001 con el mismo control; la PK es GUID.
- **Tabla `REMESA_SECUENCIA`:** el ER de formalización la dibujaba como concepto; el código usa SEQUENCE nativa, más simple en SQL Server.
- **Pedir el número antes de validar topes:** un rechazo quemaría consecutivos.

## Consecuencias

- Huecos posibles si la transacción pide `NEXT VALUE` y luego falla el commit (SQL Server no revierte secuencias). El rechazo de tope no llega a ese punto.
- `StartupVerifier` exige `start_value` 1000001.
- El C4/ER de `definicion/03` muestra tabla conceptual; el esquema real está en [diagramas.md](../diagramas.md).

## Evidencia

- Migración `InitialCreate`
- `Repositories.RemesaSequence`
- `SaleUseCases.RegistrarVentaUseCase`

## Cómo desafiar

Cotizar/vender con valor 1500001 (422) y luego una venta válida: el número no debe saltar por el rechazo.
