# AGENTS.md — sdd-kit (v1.3.0)

> **Esto es un índice, no la historia.** Estado actual → `docs/AGENT_STATE.md`.

## ⚠️ Protocolo de contexto

El modelo tiene **65 536 tokens** y el prompt **no se trunca**.

1. **Al arrancar**: leer solo `docs/AGENT_STATE.md`.
2. **Nunca leer un módulo entero** (>400 L). `grep` primero, luego `read` con `offset`/`limit`.
3. **Salida de comandos acotada**: `| head -n 40`, `| tail -n 30`.
4. **Exploración amplia → subagente**: contexto propio, devuelve resumen ≤300 tokens.
5. **Hallazgos de código → a disco**: escribir a `scratch/notes.md`.
6. **Checkpoint tras cada micro-tarea**: actualizar `docs/AGENT_STATE.md`.
7. **Al cerrar sesión**: verificar `docs/AGENT_STATE.md` refleja el estado actual.

## 🛡️ Reglas anti-regresión

- **Baseline tests**: 393/393 assertions OK — re-verificar a cada reprise
- **AGENT_STATE.md**: INTENTIONNEMENT no commité (en `.gitignore`) — journal de développement interne
- **Mensajes CLI**: ayuda `sdd help`, briefs ágiles y dashboard localizados FR/EN/ES según `sdd.toml` `[projet] lang`
- **Dashboard ASCII**: trilingüe FR/EN/ES según `sdd.toml` `[projet] lang` (en ambos modos `classic` y `agile`) + `--json`
- **Dogfood**: sdd se usa en otros proyectos — nunca romper la CLI existente
- **Distribution**: `nupkg/sdd.1.3.0.nupkg` + `.github/workflows/release.yml` (binarios standalone osx-arm64/linux-x64/win-x64) — licencia MIT

## Arquitectura

- **CLI**: `dotnet` / C# (`net10.0`, cero dependencias NuGet, compatible AOT/trimming) → `sdd.1.3.0.nupkg`
- **MCP**: servidor JSON-RPC 2.0 stdio integrado (`sdd mcp`)
- **Tests**: runner C# integrado sin dependencias (`dotnet run --project tests/Sdd.Tests`, 393 assertions)
- **Config**: `sdd.toml` (`[projet] lang = "fr"|"en"|"es"`, `mode = "classic"|"agile"`)
- **Dogfood**: otros proyectos vendorizan `tools/sdd/sdd.1.3.0.nupkg`

## Servicios

| Servicio | Puerto | Notas |
|---|---|---|
| CLI | — | `dotnet run --project src/Sdd.Cli` |

## Convenciones

- Commits en francés: `type(scope): descripción corta`
- Tests verdes antes de todo merge
- `dotnet run --project tests/Sdd.Tests` para tests
- Lint bilingue FR/EN + L008 según la locale
- CI: annotations ::error no fuient plus el log

## Regla de decisión transversal

> **¿Esto sigue siendo cierto si borro el proyecto que lo originó?**
> - **Sí** → `_transversal/` (wiki transversal)
> - **No** → dentro del repo, junto a las fuentes crudas
> - **Aplica a todo agente, siempre** → `~/ConteXto/REGLAS-CONTEXTO-AGENTES.md`

Ver también: `~/obsidian-proyectos/_transversal/index.md` — catálogo de lecciones transversales.

## Reglas de Git, Versionado y Releases

- **Commits y push normales:** Cuando se pida hacer `commit` y `push`, subir los cambios a `main` **sin** modificar `<Version>` en `src/Sdd.Cli/Sdd.Cli.csproj` y **sin** crear tags.
- **Publicar una nueva versión (release):** Solo cuando se pida explícitamente publicar un release o nueva versión:
  1. Verificar que los tests (`dotnet run --project tests/Sdd.Tests`) y `dotnet run --project src/Sdd.Cli -- lint --ci` pasen sin errores.
  2. Consultar el último tag con `git describe --tags --abbrev=0` y calcular la siguiente versión SemVer (`vX.Y.Z`) según los cambios (patch, minor o major).
  3. Hacer `commit` y `push` a `main` si hay cambios pendientes (sin editar `<Version>` en el `.csproj`, ya que CI toma la versión del tag).
  4. Crear y subir el tag: `git tag vX.Y.Z && git push origin vX.Y.Z` para disparar el workflow `.github/workflows/release.yml` (GitHub Release + NuGet.org vía Trusted Publishing).
- **Guardrails de Release y NuGet.org:**
  - **Tags inmutables:** Nunca reutilizar ni sobreescribir un tag que ya haya creado un GitHub Release o publicado en NuGet.org; ante cualquier corrección posterior, avanzar siempre a `vX.Y.Z+1`.
  - **NuGet Trusted Publishing (OIDC):** No usar API keys manuales. En `.github/workflows/release.yml` (`NuGet/login@v1`), mantener `user: lucasteach` (creador de la política), nunca el nombre de la organización (`Mavalogic`).
  - **Runners de CI:** Mantener `macos-latest` (no fijar versiones retiradas como `macos-14`).
  - **Imágenes en `README.md`:** Usar siempre URLs absolutas HTTPS de dominios de confianza (`https://raw.githubusercontent.com/mavalogic/sdd-kit/main/docs/assets/...`), nunca rutas relativas, para evitar bloqueos al renderizar el paquete en NuGet.org.