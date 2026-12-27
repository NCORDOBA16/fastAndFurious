# Diagrama de arquitectura AWS (Anexo 2)

**Estado:** diseño aceptado (ADR-011, T-14 C).  
**Alcance:** una sola arquitectura. El runtime Azure de la prueba Full Stack se documenta aparte.

Caso de uso: picos de **5.000 envíos/minuto**. La venta y el número de remesa responden en **&lt; 500 ms**. Por cada venta se generan y custodian PDF de remesa y factura, se transmite la factura a DIAN (3–10 s, caídas) y se notifica al remitente cuando el documento queda validado. Cero pérdida de remesas o facturas.

La API emite **JWT propio** (HMAC-SHA256). Cognito no forma parte del diseño (P-32 A).

---

## 1. Diagrama único

```mermaid
flowchart TB
    subgraph users [Usuarios]
        OP[Operador Angular]
    end

    subgraph edge [Borde]
        R53[Route 53]
        CF[CloudFront]
        S3SPA[S3 SPA]
        WAF[AWS WAF]
        ALB[ALB HTTPS]
    end

    subgraph vpc [VPC]
        subgraph pub [Subredes publicas]
            NAT[NAT Gateway]
        end
        subgraph priv [Subredes privadas]
            API["ECS Fargate API .NET 10<br/>JWT propio"]
            WPDF[Worker PDF Fargate]
            WDIAN[Worker DIAN Fargate]
            WNTF[Worker Notify Fargate]
            PROXY[RDS Proxy]
            RDS[(RDS PostgreSQL Multi-AZ)]
        end
        ECR[ECR]
    end

    subgraph async [Desacoplo SQS]
        Q1[SQS venta-registrada]
        Q2[SQS pdf-generado]
        Q3[SQS factura-validada]
        DLQ[DLQ por etapa]
    end

    subgraph data [Custodia y secretos]
        S3PDF["S3 PDF + KMS<br/>versionado / Object Lock"]
        SM[Secrets Manager]
        KMS[KMS]
    end

    subgraph obs [Observabilidad y aviso]
        CW[CloudWatch + X-Ray]
        SES[SES email]
        SNS[SNS SMS]
    end

    DIAN[Proveedor DIAN]

    OP --> R53
    R53 --> CF --> S3SPA
    R53 --> WAF --> ALB --> API
    API --> PROXY --> RDS
    API --> SM
    API --> Q1 --> WPDF
    WPDF --> S3PDF
    WPDF --> Q2 --> WDIAN
    WDIAN --> NAT --> DIAN
    WDIAN --> Q3 --> WNTF
    WNTF --> NAT
    NAT --> SES
    NAT --> SNS
    Q1 --> DLQ
    Q2 --> DLQ
    Q3 --> DLQ
    S3PDF --> KMS
    RDS --> KMS
    API --> CW
    WPDF --> CW
    WDIAN --> CW
    WNTF --> CW
    ECR --> API
    ECR --> WPDF
    ECR --> WDIAN
    ECR --> WNTF
```

### Lectura del diagrama

1. **Síncrono &lt; 500 ms.** Operador → WAF/ALB → API Fargate → RDS (validar, liquidar, consecutivo, insertar) → publicar `VentaRegistrada` → HTTP 201 con remesa. La API persiste y encola. PDF, DIAN y notificación quedan fuera de la request.
2. **Asíncrono.** Worker PDF consume `VentaRegistrada`, genera ambos PDF, guarda en S3 y publica `PdfGenerado`. Worker DIAN consume `PdfGenerado`, transmite con timeout y reintento exponencial; éxito publica `FacturaValidada`; agotar intentos envía a DLQ. Worker Notify consume `FacturaValidada` y envía email/SMS.
3. **Fallo DIAN.** Reintento y DLQ. La remesa ya está persistida; la venta no se pierde.
4. **Red.** API, workers y RDS viven en subredes privadas. Salida a DIAN, SES y SNS por NAT. TLS en tránsito. Cifrado en reposo de RDS y PDF con KMS.
5. **Trazabilidad.** El número de remesa es el correlation id en logs, colas y X-Ray. Alarma CloudWatch sobre profundidad de DLQ.

---

## 2. Componentes elegidos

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
| Identidad de aplicación | JWT propio emitido por la API | Access Bearer; Cognito fuera |
| Observabilidad | CloudWatch + X-Ray | Traza por número de remesa; alarma DLQ |
| Notificación | SES + SNS | Email y SMS tras validación |

---

## 3. Saga SQS (coreografía)

```mermaid
flowchart LR
    API[API Fargate] -->|VentaRegistrada| Q1[SQS venta-registrada]
    Q1 --> PDF[Worker PDF]
    PDF --> S3[S3 PDF KMS]
    PDF -->|PdfGenerado| Q2[SQS pdf-generado]
    Q2 --> DIAN[Worker DIAN]
    DIAN -->|FacturaValidada| Q3[SQS factura-validada]
    Q3 --> NTF[Worker Notify]
    Q1 --> DLQ[DLQ]
    Q2 --> DLQ
    Q3 --> DLQ
```

Idempotencia: cada worker registra `remesa + etapa` procesada. Un reintento no duplica PDF ni notificación. SQS estándar no ordena; la idempotencia por remesa cubre entregas duplicadas.

Detalle de fallo DIAN:

```mermaid
flowchart TD
    A[Worker DIAN consume PdfGenerado] --> B{Proveedor DIAN responde?}
    B -->|Exito| C[Publica FacturaValidada]
    B -->|Transitorio| D[Reintento exponencial]
    D --> B
    B -->|Intentos agotados| E[DLQ dian]
    E --> F[Alarma CloudWatch]
    C --> G[Worker Notify email/SMS]
```

---

## 4. Atributos de calidad

| Atributo | Cómo se cubre |
| --- | --- |
| &lt; 500 ms | Camino corto API + RDS; trabajo pesado fuera de la request |
| 5.000/min | Fargate horizontal, RDS Proxy, SQS como buffer |
| Cero pérdida | Persistencia antes del ack al operador; SQS durable; DLQ |
| Seguridad | VPC, WAF, TLS, KMS, secretos, IAM por rol de tarea, JWT propio |
| Trazabilidad | `remesa` como correlation id en logs, colas y X-Ray |
| Costo valle | Bajar desired count de Fargate y workers en horario nocturno |
