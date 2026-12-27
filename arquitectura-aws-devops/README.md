# Anexo 2 — Arquitectura AWS y SDLC Azure DevOps

Esta carpeta es el entregable independiente del **Anexo 2** (F3). Contiene diseño: diagrama AWS, ADR-011 corto y hoja SDLC. No aprovisiona recursos en AWS, no incluye Terraform de AWS y no se aplica infraestructura.

## Separación respecto al runtime de la prueba Full Stack

La prueba principal (F2) corre en **Azure**: Container Apps, Azure SQL, Service Bus, Blob y Application Insights. Ese runtime, con saga de demostración y stubs de DIAN y notificación, vive en el código de backend/frontend, Docker y Terraform Azure del repositorio.

El Anexo 2 diseña el escalamiento a **5.000 envíos/minuto** sobre **AWS**: ECS Fargate, RDS PostgreSQL, SQS/DLQ, S3 + KMS y JWT propio emitido por la API. PostgreSQL y SQS se conservan aquí a propósito (T-14 C). El diagrama Azure del runtime está en `definicion/03-arquitectura-c4.md` (nivel 2b).

| Pieza | Prueba Full Stack (runtime) | Anexo 2 (diseño) |
| --- | --- | --- |
| Nube | Azure | AWS |
| Cómputo | Container Apps | ECS Fargate + ECR |
| Datos | Azure SQL (SQL Server) | RDS PostgreSQL Multi-AZ + RDS Proxy |
| Mensajería | Service Bus topics + DLQ | SQS estándar + DLQ por etapa |
| Documentos | Blob versionado | S3 + KMS + versionado / Object Lock |
| Identidad | JWT propio (HMAC-SHA256) | JWT propio; Cognito fuera (P-32 A) |
| DIAN / aviso | Stubs de la saga demo | Proveedor DIAN real, SES y SNS |
| Terraform | Root Azure, no se aplica en esta fase | Fuera de alcance |

## Contenido

| Archivo | Qué entrega |
| --- | --- |
| [diagrama-aws.md](diagrama-aws.md) | Un diagrama AWS en Mermaid (VPC, flujo síncrono &lt; 500 ms, flujo asíncrono) y el flowchart de la saga SQS |
| [ADR-011-aws.md](ADR-011-aws.md) | ADR corto para el evaluador: Fargate + SQS/DLQ + RDS PostgreSQL frente a Lambda, EKS y DIAN síncrono |
| [sdlc-azure-devops.md](sdlc-azure-devops.md) | Hoja de ruta DEV → QA → PROD para un equipo de 4 con Azure DevOps |

Fuente de decisión: `definicion/07-anexo2-aws-sdlc.md`, `definicion/03-arquitectura-c4.md` (diagramas AWS) y ADR-011 / ADR-012 en `definicion/06-adr-draft.md`.

## Cómo leer los diagramas

Los bloques `mermaid` se renderizan en GitHub, Azure DevOps Repos (vista previa Markdown) y editores con soporte Mermaid. Si el evaluador no renderiza Mermaid, exportar el diagrama único a PNG o Draw.io a partir de `diagrama-aws.md`.
