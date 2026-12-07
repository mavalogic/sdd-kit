# Manuel utilisateur — SDD-Kit

![Infographie SDD-Kit v1.3 (FR)](assets/infographic-fr.jpg)

> **L'intention vérifiable dans Git, sans lourdeur bureaucratique.**
> SDD-Kit transforme la discipline humain↔agent IA en infrastructure vérifiable par CLI et CI, **sans dépendance NuGet**, en **français (`fr`), anglais (`en`) et espagnol (`es`)**.

---

## 1. Deux modes de travail : choisissez selon votre projet

SDD-Kit prend en charge **deux modes** déclarés dans `sdd.toml` (`[projet] mode`) :

| Aspect | Mode **Agile** (`--mode agile`) | Mode **Classique** (`--mode classic`, défaut) |
|---|---|---|
| **Idéal pour** | Produits itératifs à évolution rapide | Systèmes réglementés, specs formelles par phases |
| **Unité centrale** | **Épique** légère (`docs/epics/EPIC-*.md`) portant ses **Cas d'usage** (`UC-*`) | **Spécification** complète (`docs/specs/SPEC-*.md`) avec `REQ-*` et phases `P1..Pn` |
| **Exécution quotidienne** | **Backlog** (`docs/BACKLOG.md`) + **Sprint actif** (`docs/SPRINT.md`) + **Tâches** (`T-XX`) | Phases dans `SPEC-*.md` + `docs/AGENT_STATE.md` |
| **Règles lint** | `SDD-A001..A004` + `SDD-L008` (essentielles, zéro remplissage) | `SDD-L001..L008` (contrôle formel complet) |
| **Rétrocompatibilité** | Opt-in via `--mode agile` | 100 % compatible avec les dépôts v1.0 / v1.1 |

---

## 2. Démarrage rapide — Mode Agile

```bash
# 1) Initialiser le projet (langues : fr | en | es)
sdd init --projet mon-app --lang fr --mode agile

# 2) Capturer une idée dans le backlog en une ligne
sdd backlog add "Connexion OAuth Google" --prio P1

# 3) Créer une épique contenant ses cas d'usage (UC-*)
sdd new AUTH

# 4) Démarrer un sprint et ajouter des tâches vérifiables
sdd sprint start "Livrer la connexion sécurisée (UC-AUTH01)"
sdd task add UC-AUTH01 "Implémenter POST /login" --verify "dotnet test --filter Login"
sdd task add chore "Ajouter limitation de débit" --verify "dotnet test --filter RateLimit"

# 5) Générer un brief ciblé pour un agent IA
sdd agent-brief EPIC-AUTH T-01 --pour agent-backend

# 6) Vérifier, terminer les tâches et clôturer le sprint
sdd lint
sdd status
sdd task done T-01
sdd task done T-02
sdd sprint close
```

- Les **Cas d'usage (`UC-*`)** vivent **dans** le fichier de leur épique (`docs/epics/EPIC-*.md`) : un agent ou un humain obtient tout le contexte en une seule lecture. Si une épique grossit trop (>200 lignes ou >6–8 UCs), découpez-la en deux épiques.
- `docs/SPRINT.md` est **commité dans Git** afin que la CI puisse exécuter `sdd lint --ci` sur les tâches actives. À la clôture (`sdd sprint close`), le sprint est archivé dans `docs/SPRINTS-ARCHIVE.md`.
- **Couche d'honnêteté** : `sdd sprint close` refuse de fermer un sprint contenant encore des tâches ouvertes (sauf `--force`), et un sprint avec 0 tâche affiche `0 %`, jamais `100 %`.

---

## 3. Démarrage rapide — Mode Classique

```bash
sdd init --projet portail --lang fr
sdd new FACTURATION
sdd decide SPEC-FACTURATION D1 "TVA standard retenue" --ratifiee
sdd lint
sdd status
sdd trace REQ-FACTURATION01
sdd agent-brief SPEC-FACTURATION P1 --pour agent
```

---

## 4. Référence rapide des commandes

| Commande | Modes | Rôle |
|---|---|---|
| `sdd init --projet <nom> [--lang fr\|en\|es] [--mode classic\|agile]` | Tous | Initialise un projet SDD neuf (sans écrasement) |
| `sdd adopt --projet <nom> [--lang fr\|en\|es] [--mode classic\|agile]` | Tous | Audite un projet existant → `BACKLOG.md` + infrastructure SDD |
| `sdd new <FAMILLE>` | Tous | Crée `SPEC-<FAMILLE>.md` (`classic`) ou `EPIC-<FAMILLE>.md` (`agile`) |
| `sdd backlog add "<desc>" [--prio P1\|P2\|P3] [--origin <src>]` | Tous | Ajoute une entrée datée (`BKL-NNN`) à `docs/BACKLOG.md` |
| `sdd sprint start "<objectif>"` | Agile | Ouvre le prochain sprint (`S-01`, `S-02`…) dans `docs/SPRINT.md` |
| `sdd sprint close [--force]` | Agile | Archive le sprint dans `docs/SPRINTS-ARCHIVE.md` et réinitialise `docs/SPRINT.md` |
| `sdd task add <UC-ID\|bug\|chore\|tech> "<titre>" --verify "<cmd>"` | Agile | Ajoute une tâche vérifiable (`T-XX`) au sprint actif |
| `sdd task done <T-ID>` | Agile | Marque la tâche `T-XX` terminée (`[x]`) |
| `sdd lint [--ci]` | Tous | Exécute l'arbitre (`SDD-L001..L008` ou `SDD-A001..A004` + `SDD-L008`) |
| `sdd status` | Tous | Affiche le tableau de bord ASCII |
| `sdd decide <SPEC> <Dn> "<texte>" --ratifiee` | Classique | Ratifie une décision + Historique + commit atomique |
| `sdd trace <REQ>` | Classique | Affiche commits, phases et statut d'une REQ |
| `sdd agent-brief <SPEC\|EPIC> <Pn\|T-ID\|UC-ID> --pour <agent>` | Tous | Génère un brief autonome pour un agent borné |

Voir aussi : [Manual en español](MANUAL.es.md) · [English manual](MANUAL.md).

---

## Quality Gates (mode Agile) — v1.3+

### Vérification en deux couches (`sdd task done`)
Quand `sdd task done <T-ID>` s'exécute, il lance deux couches séquentielles :
1. **Couche 1 — verify local** : exécute le `verify:` de la tâche. Si échec, la tâche reste `[ ]`.
2. **Couche 2 — Gates globaux (`[gates].onTaskDone`)** : exécute les gates configurés (ex: `dotnet test`). Si un gate `required: true` échoue, la tâche reste `[ ]`.

### Gate à la clôture du sprint (`sdd sprint close`)
- Valide `git status --porcelain` si `requireCleanGitOnSprintClose = true`.
- Exécute les commandes `[gates].onSprintClose` séquentiellement.
- Abandonne si échec ; `SPRINT.md` et `SPRINTS-ARCHIVE.md` inchangés.

### Règles d'impact croisé (`[gates].impactRules`)
Exécute `git status --porcelain -u` pour les fichiers modifiés, puis :
- `only: true` → la règle se déclenche **seulement si TOUS** les fichiers modifiés matchent les patterns `match` (ex: docs-only). Avec `skipDefaultOnTaskDone: true`, omet `onTaskDone` et exécute seulement sa liste `run`.
- `only: false` (défaut) → la règle se déclenche si **AU MOINS UN** fichier modifié matche ; ajoute ses commandes `run` (dédupliquées) à la file d'exécution.

Exemple :
```toml
[gates]
onTaskDone = [
  { name = "full-test", command = "dotnet test", required = true }
]
impactRules = [
  { name = "docs-only", match = ["docs/**", "*.md"], only = true, skipDefaultOnTaskDone = true, run = ["sdd lint --ci"] },
  { name = "shared-contracts", match = ["src/**/Abstractions/**", "src/**/Api/**"], run = ["dotnet build", "dotnet test"] }
]
```

### Nouvelles règles de lint (`[lintRules]`)
| Règle | Config | Description |
|---|---|---|
| `SDD-L009` `no-existence-only-verify` | `off` \| `warn` \| `error` | Détecte les tâches dont le `verify:` ne contient **que** des vérifications d'existence (`test -f`, `test -d`, `[ -f`, `[ -d`) sans commande exécutable (`dotnet`, `npm`, `pytest`, `docker compose config`, etc.) |
| `SDD-L010` `uc-test-traceability` | `off` \| `warn` \| `error`, `testsPath` | Pour chaque `UC-*` dans les tâches closes ou `SPRINTS-ARCHIVE.md`, cherche l'identifiant UC dans `testsPath` (défaut `tests/`) (accepte `-` ou `_`). Signale les UCs clos sans traçabilité test. |

### Phase QA formelle (`[qa]` + `sdd qa *`)
| Commande | But |
|---|---|
| `sdd qa start --scope "<desc>"` | Crée/initialise `docs/QA_FINDINGS.md` avec itération active |
| `sdd qa add --severity P0\|P1\|P2 --title "<t>" [--epic <EPIC>] [--ref <UC>]` | Ajoute constatation `DISC-NNN` (auto-incrémentée), état `open` |
| `sdd qa resolve <DISC-ID> --commit <hash> [--note "<n>"]` | Marque `resolved` avec commit de résolution |
| `sdd qa status` | Affiche ouverts/résolus par sévérité ; exit 1 si sévérités bloquantes ouvertes |
| `sdd qa close` | Ferme itération **seulement si** aucune constatation ouverte en `blockingSeverities` (défaut P0,P1) |

### Blocage `epic close` (`sdd epic close <EPIC-ID>`)
Bloque si constatations `DISC-*` ouvertes en `blockingSeverités` associées à l'épique (ou globales sans épique).

### Extension du dashboard (`sdd status`)
Ajoute `qa: { active: true/false, openP0: N, openP1: N, openP2: N, resolved: N }` en sortie humaine et `--json`.

---

## 5. Vérification exécutable, Harnesses IA et serveur MCP (v1.3)

- **Vérification réelle** : `sdd task verify T-01` exécute la commande `verify:` ; `sdd task done T-01` l'exécute automatiquement et bloque la clôture en cas d'échec (`--no-verify` pour contourner explicitement).
- **Flux quotidien & JSON** : `sdd init -y --mode agile --harness all`, `sdd next [--json]`, `sdd backlog list|done|promote`, `sdd status --json`, `sdd lint --json`.
- **Harnesses IA** : `sdd harness <agents|claude|cursor|copilot|all>` génère `AGENTS.md`, `CLAUDE.md`, `.cursor/rules/sdd.mdc` et `.github/copilot-instructions.md`.
- **Serveur MCP natif** : `sdd mcp` (JSON-RPC 2.0 sur stdio) expose `sdd_status`, `sdd_lint`, `sdd_next`, `sdd_brief`, `sdd_backlog_add` et `sdd_task_done`.
