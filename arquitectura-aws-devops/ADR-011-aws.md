# ADR-011 — Arquitectura AWS para picos de admisión

- **Estado:** Aceptado
- **Fecha:** 26 de diciembre de 2026
- **Ámbito:** Anexo 2 (diseño). El runtime de la prueba Full Stack permanece en Azure.

## Contexto

La plataforma de admisión pasa de 50 a **5.000 envíos/minuto** en picos. Cada venta debe devolver el número de remesa en **menos de 500 ms**, generar y custodiar PDF de remesa y factura, transmitir la factura a DIAN (3–10 s, con caídas) y notificar al remitente cuando el documento esté validado. Se exige cero pérdida de remesas o facturas, reintentos y manejo de mensajes fallidos.

El catálogo AWS permite Lambda, ECS Fargate o EKS; SQS, SNS, EventBridge o Step Functions; RDS/Aurora o DynamoDB; Cognito opcional. La evaluación pide **una** arquitectura y la justificación frente a las alternativas.

## Decisión

**ECS Fargate + SQS/DLQ + RDS PostgreSQL Multi-AZ.** JWT propio emitido por la API.

La venta síncrona persiste en RDS y publica `VentaRegistrada`. Tres workers Fargate cubren PDF, DIAN y notificación. Documentos en S3 con KMS, versionado y Object Lock. Secretos en Secrets Manager. Borde: Route 53, CloudFront, S3 del SPA, WAF y ALB. Observabilidad: CloudWatch y X-Ray con el número de remesa como correlation id.

## Alternativas consideradas

| Opción | Por qué se descarta en este caso |
| --- | --- |
| **Lambda** | Cold start pone en riesgo los 500 ms. Workers de PDF y llamadas DIAN de hasta 10 s encajan mejor en tareas Fargate de larga duración. |
| **EKS** | El equipo de 4 no necesita el plano de control de Kubernetes para una API y tres consumidores. El costo operativo supera el beneficio. |
| **EC2 + ASG** | Más control de máquina, más parches y capacidad ociosa. Fargate cubre el pico sin administrar hosts. |
| **DynamoDB** | El dominio es relacional: parámetros, rangos, consecutivo y reporte. PostgreSQL conserva el modelo ya cerrado. |
| **Cognito** | F2 pide JWT propio; P-32 A lo mantiene en el diseño AWS. |
| **Step Functions** | El flujo es lineal (PDF → DIAN → notificación). SQS + DLQ basta y es más barato de operar. |
| **DIAN síncrono en la request** | 3–10 s y caídas romperían los 500 ms y podrían perder la venta cuando el proveedor no responde. |

## Trade-offs

| Criterio | Lectura de esta decisión |
| --- | --- |
| **Costo** | Fargate tiene un mínimo en valle. Se mitiga bajando desired count de API y workers en horario nocturno. SQS y S3 escalan con uso. EKS añadiría costo fijo de control plane. |
| **Escalabilidad** | Fargate escala horizontalmente. RDS Proxy absorbe el pico de conexiones. SQS actúa de buffer cuando DIAN o PDF van más lentos que la venta. |
| **Complejidad operativa** | Un clúster ECS, tres colas con DLQ y un RDS Multi-AZ. Menos piezas que Kubernetes o una orquestación Step Functions. El equipo opera contenedores, no nodos. |
| **Resiliencia** | Persistencia antes del ack al operador. SQS durable. Reintento exponencial hacia DIAN. DLQ y alarma cuando se agotan intentos. Multi-AZ en RDS. |

## Consecuencias

- El POST de venta persiste y encola. PDF, DIAN y notificación son asíncronos.
- Idempotencia por `remesa + etapa` en cada worker.
- SQS estándar no garantiza orden; las entregas duplicadas se absorben con esa idempotencia.
- IAM por rol de tarea: la API lee secretos y escribe la cola de venta; cada worker lee solo su cola y escribe el destino de su etapa.
- JWT, cadena de RDS y credenciales DIAN viven en Secrets Manager. KMS cifra RDS y los PDF.

## Riesgo residual

Fargate mantiene costo mínimo fuera de pico; el scaling programado lo reduce. Un mensaje en DLQ exige runbook: inspeccionar, corregir y reinyectar sin duplicar PDF ni aviso. La latencia de DIAN no afecta al operador; sí retrasa la notificación, que es el comportamiento deseado.
