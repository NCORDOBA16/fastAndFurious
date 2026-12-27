# ADR-005 — JWT HMAC-SHA256 y refresh en cookie

- **Estado:** Aceptado
- **Fecha:** 26–27 dic 2026
- **Fuente:** ADR-005, ADR-015, P-18, P-18b, P-18c, P-19, P-32 A, precisión de cookie/orígenes

## Contexto

Un solo usuario sembrado. Access de corta vida. Refresh robable si viaja en `localStorage`. Cognito fuera.

## Decisión

- Access: JWT HMAC-SHA256, 15 min, issuer `FastAndFurious`, audience `FastAndFurious.Spa`, claims `sub` y nombre. El SPA lo guarda en memoria (`AuthStore`).
- Refresh: 8 h, un solo uso, cookie `refreshToken` HttpOnly, persistido como SHA-256 hex. Familia `FamilyId`. Reuso de un token ya rotado revoca la familia.
- Password: `PasswordHasher<Usuario>`.
- Bloqueo: 5 fallos / 15 min; 403 `USER_BLOCKED`; expira a 15 min.
- Polly solo en login, logout y refresh; topes `AUTH_RETRY_*` obligatorios en API.
- Cookie local: `Secure=false`, `SameSite=Lax`. Cookie Azure (orígenes distintos): `SameSite=None`, `Secure=true`. CORS con credentials.

## Alternativas rechazadas

- **Cognito / Entra ID:** P-32 A.
- **Refresh en body o localStorage:** XSS lee el refresh.
- **SameSite=Strict en Azure con FQDN distintos:** el browser no enviaría la cookie cross-site.
- **Sesión servidor única sin JWT:** el enunciado pide JWT Bearer.
- **RSA/ECDSA:** más piezas; HMAC basta con secreto por env.

## Consecuencias

- Access corto limita daño si se filtra de memoria.
- `SameSite=None` deja CSRF residual sobre refresh (ver limitaciones).
- Reloj: `ClockSkew` 30 s.
- README publica usuario/clave de aplicación, nunca `JWT_SECRET` de Azure.

## Evidencia

- `JwtTokenService`, `RefreshCookie`, `LoginUseCase`, `RefreshUseCase`
- `frontend/src/app/core/auth/auth-api.ts` (`withCredentials`)
- Terraform `COOKIE_SAMESITE=None` en la API

## Cómo desafiar

Login, ver `Set-Cookie: refreshToken; HttpOnly`. Llamar refresh dos veces con la cookie vieja: la segunda debe 401 y revocar familia.
