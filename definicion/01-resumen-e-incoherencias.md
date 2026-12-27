# 01 — Resumen ejecutivo y detección de incoherencias

**Fase:** Formalización cerrada. Ronda de preguntas cerrada.  
**Estado:** Decisiones en `05`. ADR aceptados en `06`. HU/HT/pruebas en `08`, `09`, `10`.  
**Fecha:** 26 de diciembre de 2026  
**Fuentes:** correo y los dos PDF de `Definicion_Prueba_Tecnica/`.

---

## 1. Inventario de fuentes

| ID | Archivo | Qué aporta |
| --- | --- | --- |
| F1 | `email_prueba_tecnica.md` | Invitación, README, envío por correo |
| F2 | PDF Full Stack | .NET 10 hexagonal, Angular 22+, JWT, liquidación, HU-01 a HU-05 |
| F3 | PDF Anexo 2 | Diseño AWS, 5.000 envíos/min, SDLC Azure DevOps |
| F4 | `001_request_para_definicion.md` | C4, ADR, Desktop First, Docker, NUnit, 90% |

---

## 2. Resumen ejecutivo

**Frente A.** App Full Stack de admisión, liquidación, facturación y reporte. Backend .NET 10 hexagonal, EF Core, SQL Server, Ardalis Specification, JWT + refresh, Response Pattern, Swagger documentado y conmutable. Frontend Angular 22+ Standalone, Signals, unwrap, Desktop First. Runtime Azure con saga de demostración. Publicación con Terraform.

**Frente B.** Diseño AWS (Fargate, SQS, RDS PostgreSQL) y hoja SDLC. Se entrega aparte del runtime Azure (T-14 C).

**Requisitos propios ya cerrados:** wrapper `succeeded`/`httpCode`, unwrap, conservar query params, SQL Server, PasswordHasher, Swagger por env, endpoints documentados, NUnit + `Assert.That`, diagrama ER y diagrama de saga en Mermaid.

---

## 3. Alcance cerrado

1. Código de la prueba: Full Stack + Docker + tests 90% + saga demo.
2. Anexo 2: diagrama AWS, ADR de nube, SDLC.
3. Runtime: Azure Container Apps, Azure SQL, Service Bus, Blob.

---

## 4. Incoherencias — estado de cierre

Todas las INC que dependían de preguntas quedaron cerradas con la recomendada o con la decisión explícita del usuario. Resumen:

| ID | Cierre |
| --- | --- |
| INC-02 | P-02 A Líder Técnico |
| INC-03 | P-03 A repo local |
| INC-05 | P-04 A solo EF Core |
| INC-06 | P-05 B SQL Server |
| INC-07 / INC-10 / INC-39 | P-06 A y P-33 A: NUnit, Angular tests, 90%, Docker, Desktop First en la entrega |
| INC-08 | P-07 A Compose + README local |
| INC-09 | P-08 A Desktop First |
| INC-11 | P-09 A kilos proporcionales |
| INC-12 | P-10 A “hasta” inclusivo |
| INC-13 | P-11 A enteros COP |
| INC-14 | P-12 A volumen exacto |
| INC-15 | P-13 A AwayFromZero |
| INC-16 | P-14 A GET de parámetros obligatorio |
| INC-17 | P-15 B POST cotización |
| INC-18 | P-16 A 400 / 422 |
| INC-19 | P-17 A un solo usuario |
| INC-20 / INC-21 | P-18 B, P-18b A, P-18c A |
| INC-22 | P-19 A PasswordHasher |
| INC-23 | P-20 variable de entorno, default false |
| INC-24 a INC-33 | P-21 a P-30 recomendadas |
| INC-34 / INC-38 / INC-41 | P-31 C, T-14 C dos diagramas |
| INC-35 | P-26 A HTML; T-13 A PDF Blob en saga |
| INC-36 | P-32 A JWT propio |
| INC-37 | T-09 B, T-10 A, T-12 A |
| INC-43 a INC-48 | Polly, Blob, bloqueo, Response Pattern |
| INC-49 | Ardalis 10.0.0 |
| INC-40 | Sin MediatR comercial |

INC-04 sigue vigente como criterio de sustentación: ADR y README deben poder explicarse sin el asistente.  
INC-42: publicar en Azure no crea remoto Git.

---

## 5. Requisitos cerrados por enunciado + ronda

- .NET 10 hexagonal, Angular 22+ Signals, JWT, seeding idempotente, remesa desde 1000001.
- Tres ejemplos de liquidación y rechazos 1.500.001 / 1.21 m³.
- Response Pattern, SQL Server, Swagger documentado, ER y saga en Mermaid.
- Anexo 2 AWS + SDLC.

---

## 6. Conclusión

La ronda bloqueante está cerrada. Siguiente paquete: `08-historias-usuario.md`, `09-historias-tecnicas.md`, `10-plan-pruebas-cobertura.md`. No se implementa código en esta fase.
