# sdd — SDD-Kit CLI

[![NuGet](https://img.shields.io/nuget/v/sdd.svg?logo=nuget&color=004880)](https://www.nuget.org/packages/sdd)
[![NuGet Downloads](https://img.shields.io/nuget/dt/sdd.svg?logo=nuget&color=004880)](https://www.nuget.org/packages/sdd)

**Spec-Driven Development, made executable.** A doctrine pack + CLI that turns the SDD methodology into infrastructure: canonical templates, a rules referee, repo memory, bounded-agent briefs, and a brownfield on-ramp. Every project that follows the tool gets SDD for free; every project that drifts knows it immediately.

Spec: `docs/specs/SPEC-OUTIL-SDD.md` (FR) · License MIT · .NET 10 dotnet tool · **zero NuGet dependencies** (BCL only).

> **Manuals**: [English Manual](docs/MANUAL.md) · [Manuel en Français](docs/MANUAL.fr.md) · [Manual en Español](docs/MANUAL.es.md) · [`README.fr.md`](README.fr.md) · [`README.es.md`](README.es.md).

![SDD-Kit Workflow (EN)](https://raw.githubusercontent.com/mavalogic/sdd-kit/main/docs/assets/infographic-en.jpg)

## Why teams adopt `sdd-kit`

> [!IMPORTANT]
> **AI coding agents write code fast — but decisions get buried in private chats and "done" often hides mocks, skipped tests, or broken builds.**
> **`sdd-kit` turns engineering discipline into repository infrastructure:** every task requires executable verification, every decision is traced in Git, and no sprint or epic closes while Quality Gates fail or P0/P1 QA findings remain open. **100% local, zero SaaS, zero external dependencies, and compatible with the AI tools your team already uses.**

| Pillar | What your organization gets |
|---|---|
| **Real Quality Gates (no fake "done")** | `sdd task done` enforces two-layer checks (`verify:` + repo-wide `onTaskDone` & `impactRules`); `sdd sprint close` requires clean git + `onSprintClose`; `sdd epic close` blocks on open `P0`/`P1` QA findings; `noExistenceOnlyVerify` catches fake `test -f` checks. |
| **Institutional memory in Git** | Specs, human-ratified decisions, sprints, QA findings, and `REQ ↔ commit ↔ test` traceability live in versioned Markdown — never lost when a developer or AI session changes. |
| **Day-1 Brownfield adoption** | `sdd adopt` audits existing codebases (orphan routes, mocks/TODOs, dead links, contradictory metrics) and turns findings into an actionable backlog without rewriting anything. |
| **AI-agnostic & multilingual** | Native **MCP server (`sdd mcp`)** + automatic rules for **GitHub Copilot, Claude Code, Cursor, and Antigravity** (`sdd harness`), supporting **Classic & Agile** modes in **EN / FR / ES**. |
| **Security & Procurement friendly** | **MIT license**, **100% local**, **zero telemetry / zero SaaS** (code never leaves your network), **zero NuGet dependencies**, and standalone binaries for macOS/Linux/Windows + CI/CD. |

**1-week low-friction pilot:** run `sdd init` (or `sdd adopt` on an existing repo) → `sdd harness all` → enable `sdd-lint` in CI, and measure how many regressions the gates catch before PR/production.

Built empirically over 50+ agent↔owner sessions: verifiable intent before code, dated and statused decisions, atomic commits, an anti-forgetting backlog, a repo memory file, bounded tasks, and an honesty layer (no fake confirmations). The doctrine lives in the repo, is enforced in CI, and transfers without apprenticeship.

## Modes & Languages

- **Two modes** (`[projet] mode = "classic" | "agile"` in `sdd.toml`, default `classic`):
  - **Classic** (`--mode classic`): formal `docs/specs/SPEC-*.md` with `REQ-*`, phases, and `sdd decide`/`trace`.
  - **Agile** (`--mode agile`): lightweight `docs/epics/EPIC-*.md` (inline `UC-*` use cases), `docs/BACKLOG.md`, committed `docs/SPRINT.md`, verifiable `T-XX` tasks (`sdd backlog` / `sdd sprint` / `sdd task`), and streamlined `SDD-A001..A004` linting.
- **Three languages** (`[projet] lang = "en" | "fr" | "es"`, default `en`):
  - `sdd init --projet <name> --lang fr|en|es [--mode classic|agile]`
  - `sdd adopt --projet <name> --lang fr|en|es [--mode classic|agile]`
  - All doctrines (`DOCTRINE.{fr,en,es}.md`), templates, and lint checks support FR, EN, and ES.

## What `sdd-kit` does for a developer

A local, zero-dependency CLI (.NET 10, MIT) that turns Spec-Driven Development into repository infrastructure. It scaffolds your project, enforces quality gates on every task and sprint, keeps human decisions and `REQ ↔ commit ↔ test` traceability in Git, and connects your AI editor so you can delegate backlog items, tasks, and sprints from chat — without typing SDD commands in the terminal.

**Does:** scaffolds projects, runs `verify:` commands and gates, generates agent briefs (`sdd agent-brief`) and AI-editor connection files (`sdd harness`), exposes a built-in MCP server (`sdd mcp`), stays 100 % local with zero telemetry.
**Does not:** write business logic or spec prose, compile or test your project code, replace Jira/Azure DevOps, act as a general code linter or deployment tool.

## Commands

| Command | What it does |
|---|---|
| `sdd init --projet <name> [--lang fr\|en]` | Greenfield: scaffolds `docs/DOCTRINE.md` (embedded verbatim, project language), `AGENT_STATE.md`, `BACKLOG.md`, `docs/specs/`, CI gate workflow, `sdd.toml` |
| `sdd adopt --projet <name> [--lang fr\|en]` | Brownfield on-ramp: audits existing code (orphan routes, mocks/placeholders, dead links, fake success toasts, contradictory metrics) → each finding becomes an open `BUK-*` backlog entry with file:line origin |
| `sdd new <FAMILY>` | Creates `docs/specs/SPEC-<FAMILY>.md` from the canonical template of the project language — all sections, GWT skeleton, placeholders, zero invented prose |
| `sdd lint [--ci]` | The referee: SDD-L001..L008 + waiver audit (SDD-WVR); errors block CI, warnings don't; `--ci` = condensed output + GitHub annotations |
| `sdd status` | Normative ASCII dashboard (counters, in-flight spec, next milestone, alerts) |
| `sdd decide <SPEC> <Dn> "<text>" --ratifiee [--force]` | Ratifies a decision: updates the line, bumps minor version, appends to the history, creates one atomic git commit. Idempotent: same text → no-op |
| `sdd trace <REQ>` | Which commits mention the REQ (commit-msg convention), linked phases, bounded tasks, global status |
| `sdd agent-brief <SPEC> <Pn> --pour <agent>` | Generates a self-sufficient prompt for a bounded agent: strict scope, ratified decisions embedded, hard rules, commit/report formats |
| **Quality Gates (Agile mode)** | |
| `sdd task add <UC-ID\|bug\|chore\|tech> "<title>" --verify "<cmd>"` | Adds a verifiable task (`T-XX`) to the active sprint with executable `verify:` command |
| `sdd task done <T-ID> [--no-verify]` | Runs `verify:` then marks task `[x]`; fails if `verify` exits non-zero |
| `sdd sprint start "<goal>"` | Starts sprint `S-NN` with goal; adds gate layer on `sdd sprint close` |
| `sdd sprint close [--force]` | Validates git clean + runs `onSprintClose` gates; archives to `SPRINTS-ARCHIVE.md` |
| `sdd epic close <EPIC-ID>` | Blocks if open QA findings (`DISC-*`) in `blockingSeverities` (default P0/P1) |
| `sdd qa start\|add\|resolve\|status\|close` | Formal QA cycle: `DISC-*` findings in `docs/QA_FINDINGS.md` |
| **Configuration (`sdd.toml`)** | |
| `[gates]` | `onTaskDone`, `onSprintClose`, `requireCleanGitOnSprintClose`, `impactRules` |
| `[lintRules]` | `noExistenceOnlyVerify` (off/warn/error), `ucTestTraceability` (level, testsPath) |
| `[qa]` | `blockingSeverities` (default P0,P1), `findingsFile` (default `docs/QA_FINDINGS.md`) |

The CLI never writes spec prose. Skeleton, referee, trace — decisions stay human.

## Try it

`examples/hello-sdd/` scaffolds a throwaway project in two minutes, prints the
dashboard, and checks that its own documented output is still the real one:

```bash
bash examples/hello-sdd/demo.sh        # default: en
bash examples/hello-sdd/demo.sh fr     # same loop, French artifacts & dashboard
bash examples/hello-sdd/demo.sh es     # same loop, Spanish artifacts & dashboard
```

## Installation

Requires [.NET 10 SDK](https://dotnet.microsoft.com/download) or later.

### Via NuGet.org (Recommended)

Public download, no account, no authentication required:

```bash
dotnet tool install -g sdd
```

To update to the latest version:

```bash
dotnet tool update -g sdd
```

Verify the installation:

```bash
sdd --version
```

### Offline Installation (from GitHub Releases)

Download `sdd.<version>.nupkg` from [GitHub Releases](https://github.com/mavalogic/sdd-kit/releases) and install it from the folder containing the file:

```bash
dotnet tool install -g --add-source . sdd
```

> [!NOTE]
> After installing, you don't need to type SDD commands (`sdd task add`, `sdd backlog add`, `sdd sprint start`, …) manually in the terminal. Run `sdd harness all` once (or pass `--harness all` to `sdd init`/`sdd adopt`), and the CLI writes the AI-connection rules for your editor (AGENTS.md, CLAUDE.md, Cursor, Copilot). From then on, just ask the model from your chat: "add a task", "create a backlog item", "close the sprint". The model runs it via the built-in MCP server (`sdd mcp`) — no terminal commands needed.

## Visual Studio Professional / Enterprise integration

`sdd` installs as a global .NET tool, so it works from any terminal, including Visual Studio's integrated terminal and Package Manager Console. Visual Studio 2022 (17.14 or later) has native MCP support for GitHub Copilot agent mode: run `sdd mcp` and connect it to Copilot in VS via an `mcp.json` file so the agent can invoke SDD operations (`sdd_next`, `sdd_backlog_add`, `sdd_task_done`, …) directly from the IDE. Run `sdd harness all` once to generate `AGENTS.md`, `CLAUDE.md`, `.cursor/rules/sdd.mdc` and Copilot instructions that guide the agent inside Visual Studio.