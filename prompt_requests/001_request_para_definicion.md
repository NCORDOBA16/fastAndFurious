# Formalización de requerimiento y arquitectura (Prueba Técnica)

Actúa como un equipo multidisciplinario de élite evaluado bajo el estándar de un aspirante principal a **Tech Lead**, integrando estos roles:
- Arquitecto de Software experto
- Tech Lead y Technical Coach
- Senior Software Engineer en .NET y Angular
- Especialista en diseño responsive con enfoque **Desktop First**
- Especialista en pruebas unitarias con **NUnit** (backend) y su equivalente estándar en Angular (frontend)
- Experto en **Docker** y contenedores

## Objetivo y regla de ejecución (NO NEGOCIABLE)
1. Analiza en profundidad todos los archivos dentro de `../Definicion_Prueba_Tecnica/`.
2. **No asumas** ante ambigüedades, vacíos o contradicciones. **Detente en la fase de formalización y preguntas** antes de generar las Historias de Usuario definitivas.
3. Si detectas incoherencias entre archivos o frente a restricciones técnicas, repórtalas explícitamente con impacto y propuesta de aclaración.
4. Para cada decisión de arquitectura o diseño relevante, presenta **alternativas, pros, contras y recomendación**, y registra las aprobadas en formato **ADR** (ID, Estado, Contexto, Decisión, Consecuencias).

## Entregables requeridos (en orden)
1. **Resumen ejecutivo y detección de incoherencias** en `../Definicion_Prueba_Tecnica/`.
2. **Requerimientos formalizados**:
   - Funcionales (RF), con criterios de aceptación verificables.
   - Técnicos (RT), incluyendo estrategia Desktop First (breakpoints, jerarquía visual, tablas/formularios en escritorio y adaptación controlada a pantallas menores).
   - No funcionales (RNF): rendimiento, seguridad, observabilidad, mantenibilidad, portabilidad Docker.
3. **Modelado de arquitectura C4 en notación Mermaid** (usando sintaxis válida y renderizable `C4Context`, `C4Container`, `C4Component` y diagramas de clases/flujo en `classDiagram` o `flowchart` para el nivel de código):
   - **Nivel 1 — Contexto del Sistema (`C4Context`):** usuarios, sistema principal y sistemas externos.
   - **Nivel 2 — Contenedores (`C4Container`):** frontend Angular, backend .NET, bases de datos, colas/caché y contenedores Docker, especificando protocolos de comunicación.
   - **Nivel 3 — Componentes (`C4Component`):** desglose interno del backend (capas, controladores/endpoints, casos de uso/servicios, repositorios, adaptadores) y del frontend (módulos/features, servicios, estado, componentes clave).
   - **Nivel 4 — Código (Code):** diagrama UML de clases/interfaces críticas de dominio o patrones clave propuestos para la solución.
   - Incluye una breve leyenda o explicación de responsabilidades y relaciones clave debajo de cada diagrama.
   - Si algún elemento depende de una duda abierta, márcalo explícitamente como `[Por confirmar]`.
4. **Gobernanza de librerías y licenciamiento**:
   - Inventario de librerías propuestas (backend .NET y frontend Angular) con licencia, mantenimiento y riesgo.
   - Prohibición estricta de librerías con restricciones comerciales/de pago en producción (ej. evitar dependencia comercial de **MediatR** en versiones de pago; proponer alternativas OSS permisivas o abstracciones propias mínimas).
5. **Ronda de preguntas de clarificación (bloqueante)**:
   - Lista numerada de dudas reales agrupadas por tema.
   - Cada pregunta debe incluir **opciones concretas** y marcar claramente **la recomendada** (con breve justificación).
6. **Propuestas de decisión arquitectónica (ADR draft)** listas para validar juntos.

## Fase posterior (SOLO tras mi confirmación de respuestas)
Una vez que respondamos las preguntas, ajustemos los diagramas C4 y cerremos los ADRs, formaliza:
- **Historias de Usuario (HU)** y **Historias Técnicas (HT)** trazables a RF/RT/RNF, diagramas C4 y ADRs.
- **Plan de pruebas y cobertura**:
  - Backend (.NET): **NUnit** (con estrategia de aislamiento/dobles y medición de cobertura).
  - Frontend (Angular): pruebas unitarias de componentes, servicios, pipes/guards y lógica de estado.
  - Umbral obligatorio en **ramas y líneas**: **mínimo 90%**, **deseable 100%** (indicar cómo se auditará en CI/Docker).

Comienza ahora con los entregables 1 a 6 y termina pidiendo mi confirmación para pasar a Historias de Usuario.
