# sdd — SDD-Kit CLI

**El Spec-Driven Development, hecho ejecutable.** Un paquete de doctrina + una CLI que transforma la metodología SDD en infraestructura: plantillas canónicas, árbitro de reglas, memoria del repositorio, briefs de agentes acotados y *onramp brownfield*. Todo proyecto que sigue la herramienta obtiene SDD gratis; todo proyecto que se desvía lo sabe de inmediato.

Spec: `docs/specs/SPEC-OUTIL-SDD.md` (FR) · Licencia MIT · herramienta `dotnet` .NET 10 · **cero dependencias NuGet** (solo BCL).

> **Manuales**: [Manual en Español](docs/MANUAL.es.md) · [English Manual](docs/MANUAL.md) · [Manuel en Français](docs/MANUAL.fr.md) · [`README.md`](README.md) · [`README.fr.md`](README.fr.md).

![Flujo SDD-Kit (ES)](docs/assets/infographic-es.jpg)

## Por qué los equipos adoptan `sdd-kit`

> [!IMPORTANT]
> **Los agentes de IA escriben código rápido — pero las decisiones quedan enterradas en chats privados y un «terminado» suele ocultar mocks, tests omitidos o builds rotos.**
> **`sdd-kit` convierte la disciplina de ingeniería en infraestructura dentro del repositorio:** cada tarea exige verificación ejecutable, cada decisión queda trazada en Git y ningún sprint ni épica se cierra si fallan los Quality Gates o quedan hallazgos QA P0/P1 abiertos. **100 % local, cero SaaS, cero dependencias externas y compatible con las herramientas de IA que tu equipo ya utiliza.**

| Pilar | Qué gana tu organización |
|---|---|
| **Quality Gates reales (cero falsos «terminado»)** | `sdd task done` exige dos capas (`verify:` + `onTaskDone` e `impactRules`); `sdd sprint close` valida git limpio + `onSprintClose`; `sdd epic close` bloquea con `P0`/`P1` abiertos en QA; `noExistenceOnlyVerify` detecta verificaciones falsas tipo `test -f`. |
| **Memoria institucional en Git** | Specs, decisiones ratificadas por humanos, sprints, hallazgos QA y trazabilidad `REQ ↔ commit ↔ test` viven en Markdown versionado — nunca se pierden al cambiar de desarrollador o sesión de IA. |
| **Adopción Brownfield desde el día 1** | `sdd adopt` audita repositorios existentes (rutas huérfanas, mocks/TODOs, enlaces rotos, métricas contradictorias) y genera un backlog accionable sin reescribir nada. |
| **Agnóstico de IA y trilingüe** | **Servidor MCP nativo (`sdd mcp`)** + reglas automáticas para **GitHub Copilot, Claude Code, Cursor y Antigravity** (`sdd harness`), en modos **Clásico y Ágil** y en **ES / EN / FR**. |
| **Aprobación fácil en Seguridad y Compras** | **Licencia MIT**, **100 % local**, **cero telemetría / cero SaaS** (el código nunca sale de tu red), **cero dependencias NuGet** y binarios standalone para macOS/Linux/Windows + CI/CD. |

**Piloto de 1 semana sin fricción:** ejecuta `sdd init` (o `sdd adopt` en un repo real) → `sdd harness all` → activa `sdd-lint` en CI, y mide cuántas regresiones atrapan los gates antes de llegar a PR/producción.

Construida empíricamente a lo largo de más de 50 sesiones agente↔responsable: intención verificable antes del código, decisiones fechadas y con estado, commits atómicos, un backlog anti-olvido, un archivo de memoria del repositorio, tareas acotadas y una capa de honestidad (ninguna falsa confirmación). La doctrina vive en el repositorio, se defiende en CI y se transmite sin curva de aprendizaje.

## Modos e idiomas

- **Dos modos** (`[projet] mode = "classic" | "agile"` en `sdd.toml`, por defecto `classic`):
  - **Clásico** (`--mode classic`): especificaciones formales `docs/specs/SPEC-*.md` (`REQ-*`, fases, `sdd decide`/`trace`).
  - **Ágil** (`--mode agile`): épicas ligeras `docs/epics/EPIC-*.md` (casos de uso `UC-*` integrados), `docs/BACKLOG.md`, sprint activo en el repo `docs/SPRINT.md`, tareas verificables `T-XX` (`sdd backlog` / `sdd sprint` / `sdd task`) y lint ligero `SDD-A001..A004`.
- **Tres idiomas** (`[projet] lang = "en" | "fr" | "es"`, por defecto `en`):
  - `sdd init --projet <nombre> --lang fr|en|es [--mode classic|agile]`
  - `sdd adopt --projet <nombre> --lang fr|en|es [--mode classic|agile]`
  - Las doctrinas (`DOCTRINE.{fr,en,es}.md`), plantillas y el árbitro de reglas soportan FR, EN y ES.

## ¿Para qué sirve `sdd-kit` como programador?

CLI local y sin dependencias (.NET 10, MIT) que convierte el Desarrollo Impulsado por Especificaciones (SDD) en infraestructura de repositorio. Scaffolda tu proyecto, impone Quality Gates en cada tarea y sprint, mantiene decisiones humanas y trazabilidad `REQ ↔ commit ↔ test` en Git, y conecta tu editor de IA para delegar backlog, tareas y sprints desde el chat — sin teclear comandos de SDD en la terminal.

**Hace:** scaffenea proyectos, ejecuta `verify:` y gates, genera briefs (`sdd agent-brief`) y archivos de conexión para editores IA (`sdd harness`), expone MCP integrado (`sdd mcp`), todo local, cero telemetría.
**No hace:** escribir lógica de negocio ni prosa de especificación, compilar ni probar tu código, reemplazar Jira/Azure DevOps, ser linter de código general o herramienta de despliegue.

## Comandos

| Comando | Qué hace |
|---|---|
| `sdd init --projet <nombre> [--lang fr\|en\|es]` | Greenfield: crea `docs/DOCTRINE.md` (verbatim embebido, idioma del proyecto), `AGENT_STATE.md`, `BACKLOG.md`, `docs/specs/`, el workflow de CI y `sdd.toml` |
| `sdd adopt --projet <nombre> [--lang fr\|en\|es]` | Onramp brownfield: audita el código existente (rutas huérfanas, mocks/placeholders, enlaces rotos, falsas confirmaciones, métricas contradictorias) → cada hallazgo se convierte en una entrada `BUK-*` abierta con origen archivo:línea |
| `sdd new <FAMILIA>` | Crea `docs/specs/SPEC-<FAMILIA>.md` desde la plantilla canónica del idioma del proyecto — todas las secciones, esqueleto GWT, placeholders, cero prosa inventada |
| `sdd lint [--ci]` | El árbitro: SDD-L001..L008 + auditoría de waivers (SDD-WVR); los errores bloquean la CI, los warnings no; `--ci` = salida condensada + anotaciones de GitHub |
| `sdd status` | Panel de control ASCII normativo (contadores, spec en curso, próximo hito, alertas) |
| `sdd decide <SPEC> <Dn> "<texto>" --ratifiee [--force]` | Ratifica una decisión: actualiza la línea, incrementa la versión menor, agrega al Historial y crea un commit git atómico. Idempotente: texto idéntico → no-op |
| `sdd trace <REQ>` | Qué commits mencionan la REQ (convención commit-msg), fases vinculadas, tareas acotadas, estado global |
| `sdd agent-brief <SPEC> <Pn> --pour <agente>` | Genera un prompt autosuficiente para un agente acotado: alcance estricto, decisiones ratificadas incrustadas, reglas duras, formatos de commit/reporte |

La CLI nunca escribe prosa de especificación. Esqueleto, árbitro, trazabilidad — las decisiones siguen siendo humanas.

## Probar

`examples/hello-sdd/` crea un proyecto efímero en dos minutos, muestra el
panel de control y verifica que su propia salida documentada siga siendo la real:

```bash
bash examples/hello-sdd/demo.sh        # por defecto: en
bash examples/hello-sdd/demo.sh fr     # mismo ciclo, artefactos y dashboard FR
bash examples/hello-sdd/demo.sh es     # mismo ciclo, artefactos y dashboard ES
```

## Instalación

Requiere [.NET 10 SDK](https://dotnet.microsoft.com/download) o una versión posterior.

### Vía NuGet.org (Recomendado)

Descarga pública, sin cuenta y sin autenticación:

```bash
dotnet tool install -g sdd
```

Para actualizar a la última versión:

```bash
dotnet tool update -g sdd
```

Verificar la instalación:

```bash
sdd --version
```

### Instalación sin conexión (desde GitHub Releases)

Descarga `sdd.<version>.nupkg` desde las [releases de GitHub](https://github.com/mavalogic/sdd-kit/releases) e instálalo desde la carpeta que contiene el archivo:

```bash
dotnet tool install -g --add-source . sdd
```

> [!NOTE]
> Después de instalar, no hace falta escribir comandos de SDD (`sdd task add`, `sdd backlog add`, `sdd sprint start`, …) a mano en la terminal. Ejecutá `sdd harness all` una vez (o pasá `--harness all` a `sdd init`/`sdd adopt`), y la CLI escribe las reglas de conexión para tu editor (AGENTS.md, CLAUDE.md, Cursor, Copilot). A partir de ahí, solo pedísle al modelo desde el chat: "agregá una tarea", "creá un ítem de backlog", "cerrá el sprint". El modelo lo ejecuta vía MCP integrado (`sdd mcp`) — sin comandos de terminal.

## Integración con Visual Studio Professional / Enterprise

`sdd` se instala como herramienta .NET global, por lo que funciona desde cualquier terminal, incluida la terminal integrada y la Consola del Administrador de Paquetes de Visual Studio. Visual Studio 2022 (17.14 o superior) tiene soporte nativo de MCP para el modo agente de GitHub Copilot: ejecutá `sdd mcp` y conectalo a Copilot en VS mediante un archivo `mcp.json` para que el agente invoque operaciones SDD (`sdd_next`, `sdd_backlog_add`, `sdd_task_done`, …) directamente desde el IDE. Ejecutá `sdd harness all` una vez para generar `AGENTS.md`, `CLAUDE.md`, `.cursor/rules/sdd.mdc` y las instrucciones de Copilot que guían al agente dentro de Visual Studio.