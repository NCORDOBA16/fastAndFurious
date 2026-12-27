# ADR-012 — Cadena SQL cifrada con AES-256-GCM

- **Estado:** Aceptado
- **Fecha:** 27 dic 2026
- **Fuente:** RNF-02, guías de despliegue, runtime API. No estaba como ADR numerado en `definicion/06`.

## Contexto

La cadena SQL contiene password. Inyectarla en claro en env o en `appsettings` la deja en dumps, logs de orquestador y state. El evaluador debe poder rotar.

## Decisión

La API solo acepta:

- `CONNECTIONSTRING_AES_KEY`: Base64 de 32 bytes
- `CONNECTIONSTRING_CIPHERTEXT`: Base64 de nonce 12 || ciphertext || tag 16

`AesGcmConnectionStringProtector.DecryptFromEnvironment` falla si falta cualquiera o el payload es inválido. Sin fallback a texto plano ni a `ConnectionStrings__SqlServer`.

Herramientas: `scripts/encrypt-connection-string.ps1` y `backend/tools/EncryptConnectionString`.

Compose usa un segundo ciphertext (`CONNECTIONSTRING_CIPHERTEXT_DOCKER`) porque el host SQL cambia.

## Alternativas rechazadas

- **Cadena en claro en env:** más simple; incumple el endurecimiento pedido en README/guías.
- **User secrets / Key Vault:** Key Vault quedó fuera (T-09 B). User secrets no cubren Compose/Azure igual.
- **AES-CBC sin tag:** sin integridad autenticada.
- **Default de clave en código:** prohibido; no hay default silencioso.

## Consecuencias

- Arranque falla cerrado si el operador olvida las variables.
- `.env.example` y `launchSettings.json` traen material de **demo** para arranque local: riesgo documentado.
- Terraform inyecta ciphertext y clave como secretos de Container App.
- El output `sql_connection_string` de Terraform es sensible y no se entrega a la API.

## Evidencia

- `AesGcmConnectionStringProtector.cs`
- `RequiredEnvironment.ConnectionString`
- `ConnectionStringProtectorTests`

## Cómo desafiar

Quitar `CONNECTIONSTRING_AES_KEY` y arrancar: el proceso no debe levantar. No debe existir lectura de `ConnectionStrings:SqlServer` en `Program.cs`.
