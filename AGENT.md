# AGENT.md

Reglas permanentes de este repositorio. Aplican en todas las sesiones.

## Skills (obligatorio)

Antes de implementar, leer y seguir las skills aplicables al trabajo. No implementar backend, frontend, tests, Docker o Terraform sin haber cargado la skill correspondiente.

Skills de proyecto:

- `.cursor/skills/fastandfurious-implementacion/SKILL.md` — decisiones cerradas de este repo.

Skills instaladas en `.agents/skills/`:

- Angular: `angular-new-app`, `angular-developer`
- .NET: `csharp-expert`, `setup-local-sdk`, `dotnet-webapi`, `optimizing-ef-core-queries`
- Tests: `nunit`, `test-authoring`, `test-review`, `dotnet-testability`, `dotnet-test-runner`
- Docker: `docker-project-foundations`, `docker-build-strategies`, `docker-compose-patterns`
- Terraform / Azure: `terraform-style-guide`, `azure-verified-modules`

Si una skill genérica contradice `definicion/`, un ADR aceptado o este archivo, gana la decisión del proyecto. Ejemplo: el proyecto exige NUnit; no migrar a MSTest. El Compose del proyecto puede seguir el nombre ya cerrado aunque una skill Docker prefiera `compose.yaml`.

## Repositorio local

- El repositorio Git de este proyecto es **solo local**.
- No agregar remotos, no hacer `push`, `pull` ni publicar en GitHub, Origin u otro host, salvo pedido explícito del usuario.
- No modificar `git config`.
- No crear commits salvo pedido explícito del usuario.

## Mensajes de commit (obligatorio)

Todo commit debe seguir **Conventional Commits**:

```text
<tipo>(<alcance opcional>): <resumen en imperativo>

[cuerpo opcional: qué cambió y por qué]

[pie opcional: BREAKING CHANGE, refs]
```

Tipos permitidos: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`.

Reglas:

- Resumen en imperativo, minúscula tras los dos puntos, sin punto final.
- Máximo 72 caracteres en la primera línea.
- El cuerpo explica el **porqué**, no solo el qué.
- Un commit = un cambio coherente.
- Prohibido: mensajes vagos (`update`, `cambios`, `fix`, `wip`), mezclar features no relacionadas, o saltarse hooks.

Ejemplos válidos:

```text
docs(definicion): cerrar P-03 con entrega en repo local
feat(admision): liquidar tarifa con parametros de BD
test(dominio): cubrir los tres ejemplos oficiales de IVA
```

Ejemplos inválidos:

```text
update
cambios varios
Fix stuff.
```
