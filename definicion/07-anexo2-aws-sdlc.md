# 07 — Anexo 2: arquitectura AWS y hoja SDLC (borrador)

**Estado:** Aceptado como diseño. T-14 C: diagrama AWS (este anexo) + diagrama Azure en `03`.  
**Dependencias cerradas:** P-32 A, T-14 C, ADR-011, ADR-012, ADR-013.

---

## 1. Caso de uso

La plataforma de admisión pasa de 50 a **5.000 envíos/minuto** en picos. Cada venta debe:

1. Devolver el número de remesa en **< 500 ms**.
2. Generar y custodiar PDF de remesa y factura (titular: remitente).
3. Transmitir la factura a DIAN (3–10 s, caídas).
4. Notificar al remitente cuando el documento esté validado.

Cero pérdida de remesas o facturas. Reintentos y mensajes fallidos.

---

## 2. Arquitectura propuesta (única)

Diagrama Mermaid: ver `03-arquitectura-c4.md`, sección “Diagrama AWS único”.

### Componentes elegidos

| Capa | Servicio | Rol |
| --- | --- | --- |
| DNS / CDN | Route 53 + CloudFront + S3 | SPA Angular por HTTPS |
| Perímetro | AWS WAF + ALB | Filtrado y balanceo hacia la API |
| Red | VPC, subredes públicas/privadas, NAT | API, workers y RDS fuera de Internet directo |
| Cómputo | ECS Fargate + ECR | API .NET 10 y tres workers |
| Datos | RDS PostgreSQL Multi-AZ + RDS Proxy | Ventas, parámetros, consecutivo |
| Desacoplo | SQS estándar + DLQ por etapa | PDF, DIAN, notificación |
| Documentos | S3 + KMS + versionado / Object Lock | Custodia inmutable de PDF |
| Secretos | Secrets Manager + IAM mínimo privilegio | JWT, BD, credenciales DIAN |
| Observabilidad | CloudWatch + X-Ray | Traza por número de remesa; alarma DLQ |
| Notificación | SES + SNS | Email y SMS tras validación |

### Flujo síncrono

Operador → WAF/ALB → API Fargate → RDS (transacción: validar, liquidar, consecutivo, insertar) → publicar `VentaRegistrada` → HTTP 201 con remesa.

La API no genera PDF ni llama a DIAN.

### Flujo asíncrono

1. Worker PDF consume `VentaRegistrada`, genera ambos PDF, guarda en S3, publica `PdfGenerado`.
2. Worker DIAN consume `PdfGenerado`, transmite con timeout y reintento exponencial. Éxito → `FacturaValidada`. Agotar intentos → DLQ.
3. Worker Notify consume `FacturaValidada` y envía email/SMS.

Idempotencia: cada worker registra `remesa + etapa` procesada. Un reintento no duplica PDF ni notificación.

### Por qué no otras piezas del catálogo

- **Lambda:** riesgo de cold start frente a 500 ms; workers de 10 s y PDF encajan mejor en tareas Fargate.
- **EKS:** el equipo de 4 no necesita el plano de control de Kubernetes para tres consumidores.
- **DynamoDB:** el dominio ya es relacional (parámetros, rangos, consecutivo, reporte).
- **Cognito:** F2 pide JWT propio; P-32 A lo mantiene.
- **Step Functions:** el flujo es lineal; SQS + DLQ basta y es más barato de operar.

### Atributos de calidad

| Atributo | Cómo se cubre |
| --- | --- |
| < 500 ms | Camino corto API + RDS; trabajo pesado fuera de la request |
| 5.000/min | Fargate horizontal, RDS Proxy, SQS como buffer |
| Cero pérdida | Persistencia antes del ack al operador; SQS durable; DLQ |
| Seguridad | VPC, WAF, TLS, KMS, secretos, IAM por rol de tarea |
| Trazabilidad | `remesa` como correlation id en logs, colas y X-Ray |
| Costo valle | Bajar desired count de Fargate y workers en horario nocturno |

---

## 3. ADR corto para el evaluador (extracto)

**Decisión:** ECS Fargate + SQS/DLQ + RDS PostgreSQL.  
**Frente a Lambda:** prioriza latencia estable y workers largos.  
**Frente a EKS:** prioriza operación simple para 4 desarrolladores.  
**Frente a DIAN síncrono:** protege los 500 ms y evita perder la venta cuando el proveedor cae.  
**Riesgo residual:** Fargate tiene costo mínimo en valle; se mitiga con scaling programado. SQS estándar no ordena; se mitiga con idempotencia por remesa.

ADR-011 está aceptado. Este extracto es el ADR corto del evaluador.

---

## 4. Hoja de ruta SDLC (borrador para diligenciar)

Equipo: 2 backend .NET, 2 frontend Angular. Líder Técnico: prioriza, desbloquea, revisa arquitectura, no es cuello de botella de cada PR.  
Herramientas: Azure DevOps Boards, Repos, Pipelines, Test Plans, Artifacts.  
P-06 A, P-07 A y P-33 A: CI con cobertura 90%, Docker y tests Angular.

### 1. Desarrollo e Integración (DEV)

| Campo | Contenido propuesto |
| --- | --- |
| Actividades y controles | Refinar HU con criterios de aceptación. Rama corta desde `main`. Pair en reglas de liquidación. PR con al menos un revisor del mismo stack y, si toca contrato API, un revisor cruzado. Definition of Done: código, tests, Swagger/contrato, sin secretos. El líder revisa hexagonal y parametrización, no el estilo de cada línea. |
| Herramientas / artefactos | Azure Boards (HU/tareas), Repos + branch policies, Pipeline CI: restore, build, tests, cobertura 90%, lint Angular. Ambiente DEV desplegado desde `main`. |
| Criterio para pasar a QA | PR aprobado, CI verde, tests de los 3 ejemplos y 3 rechazos en verde, feature desplegada en DEV, demo interna del flujo login → venta → impresión → reporte. |

### 2. Aseguramiento y Pruebas (QA)

| Campo | Contenido propuesto |
| --- | --- |
| Actividades y controles | Plan de pruebas funcional: auth, validaciones, liquidación, cambio de parámetro en BD, seeding, impresión, grid. Pruebas de seguridad básicas: 401, token expirado. Regresión de los ejemplos oficiales. El líder prioriza defectos que rompen nota (reglas, JWT, seeding). |
| Herramientas / artefactos | Azure Test Plans, pipeline de release a QA, datos de prueba sembrados, checklist Response Pattern. |
| Criterio para pasar a pre-productivo | Cero defectos críticos/altos abiertos. Ejemplos de liquidación exactos. Cambio de tarifa en BD reflejado sin recompilar. Credenciales de prueba documentadas. |

### 3. Alistamiento pre-productivo

| Campo | Contenido propuesto |
| --- | --- |
| Actividades y controles | Congelar alcance. Revisar secretos, CORS, HTTPS, backups de BD. Ensayo de rollback. Checklist README. Si el Anexo 2 se opera de verdad: revisar alarmas DLQ y runbooks DIAN. En esta evaluación, el alistamiento es el del paquete entregable. |
| Herramientas / artefactos | Release notes, tag Git, artefacto de pipeline, README, carpeta `/arquitectura-aws-devops`. |
| Criterio para Go-Live | Tag creado, artefactos reproducibles, rollback ensayado, aprobación del líder y del responsable de negocio/evaluación. |

### 4. Puesta en producción (Go-Live)

| Campo | Contenido propuesto |
| --- | --- |
| Actividades y controles | Ventana acordada. Despliegue por pipeline, no manual. Smoke test: login, una venta de prueba, lectura de remesa, reporte. Monitoreo de errores 401/500. El líder está en el canal de incidente. |
| Herramientas / artefactos | Azure Pipelines environment PROD con aprobación, CloudWatch/App monitoring según destino, checklist smoke. |
| Criterio para cierre | Smoke verde, sin error crítico en la ventana de observación, negocio/evaluador confirma el flujo. |

### 5. Cierre y estabilización

| Campo | Contenido propuesto |
| --- | --- |
| Actividades y controles | Observación post-entrega. Triage de hallazgos. Retro del equipo: qué del hexagonal o del seeding costó. Actualizar README si el evaluador tropezó. Deuda registrada en Boards, no en chats sueltos. |
| Herramientas / artefactos | Boards, retro, ADR actualizados a `Aceptado` o `Superseded`. |
| Criterio de cierre | Incidentes críticos en cero, documentación alineada al tag entregado, lecciones registradas. |

---

## 5. Gobierno del equipo de 4

- Un backend dueño de dominio/liquidación; el otro de API, JWT y persistencia. Revisión cruzada obligatoria en el contrato.
- Un frontend dueño de admisión/Signals; el otro de auth, guards e impresión/reporte.
- El líder mantiene el tablero, corta alcance, y es el único que acepta un cambio de regla de negocio.
- Daily corta; refinamiento dos veces por semana; demo al cierre de cada HU.
- Nadie mergea a `main` sin CI. Nadie cambia un parámetro de negocio en código.

---

## 6. Qué falta para convertir esto en entrega

1. Exportar el diagrama AWS a Draw.io/PNG si el evaluador no renderiza Mermaid.
2. Pasar la tabla SDLC a limpio en `/arquitectura-aws-devops` al implementar.
3. El runtime Azure no sustituye este diseño (T-14 C).
