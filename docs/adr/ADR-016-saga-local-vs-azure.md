# ADR-016 — Saga de demostración: adaptador local frente a infraestructura Azure

- **Estado:** Aceptado como demo local. **Gap** respecto al C4 Azure de formalización.
- **Fecha:** 27 dic 2026
- **Fuente:** RF-19, HT-09, ADR-013, ADR-019, P-31 C. Código: `LocalEventPublisher`.

## Contexto

La venta debe responder 201 sin esperar PDF/DIAN. La formalización dibujó coreografía Service Bus en Azure y un adaptador local si el bus no está. El repo debía poder demostrarse en Compose sin Azure.

## Decisión implementada

Tras persistir, `RegistrarVentaUseCase` llama `IEventPublisher.PublishVentaRegistradaAsync`. El único adaptador registrado es `LocalEventPublisher`: stdout JSON Lines + cola en proceso. `LocalSagaProcessor` ejecuta auditoría, PDF stub a disco, DIAN stub y notificación stub. Idempotencia remesa+etapa. DLQ en `saga-data/dlq`. `SAGA_FORCE_FAIL_STAGE=dian` fuerza el fallo.

Terraform **sí** aprovisiona Service Bus, Blob y cuatro Container Apps worker. La API **no** publica al bus. Los workers no tienen código en este repositorio.

## Alternativas rechazadas (en la formalización)

- **DIAN síncrono en el POST:** latencia y acoplamiento; fuera de alcance.
- **Orquestador central / MassTransit:** T-05 A pide coreografía.
- **No hacer saga:** RF-19 pide demo mínima.

## Alternativa no implementada (deuda)

Adaptador Azure de `IEventPublisher` + workers en el repo + logs/PDF a Blob. Eso cerraría HT-09 en el runtime desplegado.

## Consecuencias

- Compose demuestra la coreografía sin Azure.
- El diagrama C4 nivel 2b de `definicion/03` describe la infra, no el publicador actual.
- Un revisor que solo mire Azure Portal verá workers Running y puede sobrepuntuar RF-19.
- Ver [limitaciones-y-riesgos.md](../limitaciones-y-riesgos.md) §1.

## Evidencia

- `Infrastructure/DependencyInjection.cs` (`LocalEventPublisher`)
- `Infrastructure/Events/LocalEventPublisher.cs`
- `Infrastructure/Saga/LocalSagaProcessor.cs`
- Búsqueda `SERVICEBUS` en `backend/src`: sin lecturas
- Inventario: topics y workers vivos

## Cómo desafiar

Registrar una venta en Azure y mirar métricas del topic `venta-registrada`. Si no hay mensajes, el gap está confirmado. En local, buscar la línea stdout `venta-registrada` con `"adapter":"local"`.
