# ADR-003 — Seed solo inserción

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-003, RF-03, RF-15, HU-07, P-14 A

## Contexto

El evaluador debe cambiar IVA o tarifa en SQL y reiniciar. Si el seed hace upsert, pisa el cambio y la prueba falla.

## Decisión

`DataSeeder` inserta usuario, ciudades, parámetros y rangos **solo si no existen** (usuario por `UserName`, ciudad por `Codigo`, parámetro por `Clave`). No actualiza valores.

`StartupVerifier` comprueba presencia y, para el usuario, que el hash verifique contra `SEED_PASSWORD` (default `Operador.2026!`).

## Alternativas rechazadas

- **Upsert / MERGE de parámetros:** impide HU-07.
- **Seed solo en migración:** un cambio de catálogo exige nueva migración; el evaluador no editaría “en vivo” con la misma claridad.
- **Pantalla de administración de tarifas:** fuera de alcance (HU-07: no hay CRUD de parámetros).

## Consecuencias

- Reiniciar no restaura `IvaTasa=0.19`.
- Rotar `SEED_PASSWORD` sin borrar el usuario deja readiness en fallo.
- Ciudades extra en BD no se borran; el verificador exige al menos las 32.

## Evidencia

- `Infrastructure/Seed/DataSeeder.cs`
- `Infrastructure/Seed/SeedCatalog.cs`
- `Infrastructure/Seed/StartupVerifier.cs`
- Test `SeederTests` (`Category=Oficial`)

## Cómo desafiar

`UPDATE Parametros SET Valor = 0.05 WHERE Clave = 'IvaTasa';` reiniciar, `GET /api/parametros`.
