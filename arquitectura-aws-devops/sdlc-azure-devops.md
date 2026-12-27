# Hoja de ruta SDLC — Azure DevOps (DEV → QA → PROD)

**Estado:** diseño aceptado (ADR-012).  
**Equipo:** 2 backend .NET, 2 frontend Angular.  
**Líder Técnico:** prioriza, desbloquea, revisa arquitectura. No es cuello de botella de cada PR.  
**Herramientas:** Azure DevOps Boards, Repos, Pipelines, Test Plans, Artifacts.  
**Calidad cerrada:** CI con cobertura 90%, Docker y tests Angular (P-06 A, P-07 A, P-33 A).

Escenario: tres ambientes — Desarrollo (DEV), Pruebas (QA) y Producción (PROD). El runtime Terraform de la prueba Full Stack usa un ambiente demo (T-08 A); esta hoja describe el ciclo de liberación del módulo logístico.

---

## Tabla diligenciada

### 1. Desarrollo e Integración (DEV)

| Campo | Contenido |
| --- | --- |
| Actividades y controles | Refinar HU con criterios de aceptación. Rama corta desde `main`. Pair en reglas de liquidación. PR con al menos un revisor del mismo stack y, si toca contrato API, un revisor cruzado. Definition of Done: código, tests, Swagger/contrato, sin secretos. El líder revisa hexagonal y parametrización, no el estilo de cada línea. |
| Herramientas / artefactos | Azure Boards (HU/tareas), Repos + branch policies, Pipeline CI: restore, build, tests, cobertura 90%, lint Angular. Ambiente DEV desplegado desde `main`. |
| Criterio para pasar a QA | PR aprobado, CI verde, tests de los 3 ejemplos y 3 rechazos en verde, feature desplegada en DEV, demo interna del flujo login → venta → impresión → reporte. |

### 2. Aseguramiento y Pruebas (QA)

| Campo | Contenido |
| --- | --- |
| Actividades y controles | Plan de pruebas funcional: auth, validaciones, liquidación, cambio de parámetro en BD, seeding, impresión, grid. Pruebas de seguridad básicas: 401, token expirado. Regresión de los ejemplos oficiales. El líder prioriza defectos que rompen nota (reglas, JWT, seeding). |
| Herramientas / artefactos | Azure Test Plans, pipeline de release a QA, datos de prueba sembrados, checklist Response Pattern. |
| Criterio para pasar a pre-productivo | Cero defectos críticos/altos abiertos. Ejemplos de liquidación exactos. Cambio de tarifa en BD reflejado sin recompilar. Credenciales de prueba documentadas. |

### 3. Alistamiento pre-productivo

| Campo | Contenido |
| --- | --- |
| Actividades y controles | Congelar alcance. Revisar secretos, CORS, HTTPS, backups de BD. Ensayo de rollback. Checklist README. Si el Anexo 2 se opera de verdad: revisar alarmas DLQ y runbooks DIAN. En esta evaluación, el alistamiento es el del paquete entregable. |
| Herramientas / artefactos | Release notes, tag Git, artefacto de pipeline, README, carpeta `/arquitectura-aws-devops`. |
| Criterio para Go-Live | Tag creado, artefactos reproducibles, rollback ensayado, aprobación del líder y del responsable de negocio/evaluación. |

### 4. Puesta en producción (Go-Live)

| Campo | Contenido |
| --- | --- |
| Actividades y controles | Ventana acordada. Despliegue por pipeline, no manual. Smoke test: login, una venta de prueba, lectura de remesa, reporte. Monitoreo de errores 401/500. El líder está en el canal de incidente. |
| Herramientas / artefactos | Azure Pipelines environment PROD con aprobación, CloudWatch/App monitoring según destino, checklist smoke. |
| Criterio para cierre | Smoke verde, sin error crítico en la ventana de observación, negocio/evaluador confirma el flujo. |

### 5. Cierre y estabilización

| Campo | Contenido |
| --- | --- |
| Actividades y controles | Observación post-entrega. Triage de hallazgos. Retro del equipo: qué del hexagonal o del seeding costó. Actualizar README si el evaluador tropezó. Deuda registrada en Boards, no en chats sueltos. |
| Herramientas / artefactos | Boards, retro, ADR actualizados a `Aceptado` o `Superseded`. |
| Criterio de cierre | Incidentes críticos en cero, documentación alineada al tag entregado, lecciones registradas. |

---

## Gobierno del equipo de 4

- Un backend dueño de dominio/liquidación; el otro de API, JWT y persistencia. Revisión cruzada obligatoria en el contrato.
- Un frontend dueño de admisión/Signals; el otro de auth, guards e impresión/reporte.
- El líder mantiene el tablero, corta alcance, y es el único que acepta un cambio de regla de negocio.
- Daily corta; refinamiento dos veces por semana; demo al cierre de cada HU.
- Nadie mergea a `main` sin CI. Nadie cambia un parámetro de negocio en código.

## Controles transversales

| Control | Aplicación |
| --- | --- |
| Trunk-based corto | Ramas de vida corta desde `main`; `main` protegida |
| Calidad | CI falla bajo 90% de cobertura; 3 ejemplos y 3 rechazos al 100% |
| Seguridad | Secretos fuera del repo; PR sin credenciales; 401 y token expirado en QA |
| Contrato | Swagger/Response Pattern revisados cuando cambia la API |
| Liberación | Pipeline por ambiente; PROD con aprobación; rollback ensayado antes del tag |
