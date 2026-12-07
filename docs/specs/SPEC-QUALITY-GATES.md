# Spécification : QUALITY-GATES
**Version** : 1.1 (Brouillon)
**Statut** : Brouillon
**Créée** : 2026-12-06
**Responsable** : responsable du projet

## Historique
- v1.0 (2026-12-06) : Brouillon initial (généré par `sdd new QUALITY-GATES`)
- v1.1 (06/12/2026) : décisions D1–D4 ratifiées par le responsable

## Propos

Renforcer `sdd-kit` avec une **pyramide de Quality Gates** qui comble l'écart entre la vérification isolée des tâches (`--verify`) et la stabilité globale du dépôt. Quatre piliers :

1. **Vérification en deux couches** sur `sdd task done` : verify focalisé + gates globaux configurables (`onTaskDone`).
2. **Gate obligatoire** sur `sdd sprint close` : git propre + suite `onSprintClose` avant archivage.
3. **Règles d'impact croisé** basées sur `git diff` : n'exécuter que les tests pertinents selon les fichiers modifiés.
4. **Règles statiques** dans `sdd lint` : détection de `verify` d'existence seule + traçabilité UC ↔ tests.
5. **Phase QA formelle** : gestion itérative de constatations `DISC-*`, blocage de `sdd epic close` sur P0/P1 ouverts, résumé dans `sdd status`.

**Principe de rétrocompatibilité stricte** : si un projet ne définit pas les sections `gates`, `lintRules` ou `qa` dans `sdd.toml`, `sdd-kit` conserve **exactement** son comportement actuel sans casser les dépôts existants.

## Portée

- **Inclus** :
  - Extension de `sdd.toml` avec sections optionnelles `[gates]`, `[lintRules]`, `[qa]`
  - `sdd task done` : exécution séquentielle verify → gates `onTaskDone` (fail-fast sur `required: true`)
  - `sdd sprint close` : validation `git status --porcelain` + exécution `onSprintClose`
  - Moteur `impactRules` : glob matching sur `git diff`, déduplication, `only` + `skipDefaultOnTaskDone`
  - `sdd lint` : règles `no-existence-only-verify` (warn/error/off) et `uc-test-traceability` (configurable `testsPath`)
  - Commandes `sdd qa start|add|resolve|status|close` + fichier `docs/QA_FINDINGS.md`
  - `sdd epic close <EPIC-ID>` bloqué par `DISC-*` ouverts en `blockingSeverities`
  - `sdd status` : section `qa: { active, openP0, openP1, openP2, resolved }`
  - Dogfooding : activation sur `sdd-kit` dès P1 (`onTaskDone = ["dotnet test ..."]`)

- **Exclus** :
  - Tout serveur externe, base de données, ou service SaaS (zéro dépendance NuGet maintenu)
  - Interface graphique / dashboard web pour les constatations QA
  - Parallélisation des gates (exécution séquentielle déterministe uniquement)
  - Migration automatique de configs existantes (opt-in explicite par le projet)

- **Frontière dure** : la définition des gates, règles d'impact, seuils QA et sévérités bloquantes est fournie par le responsable dans `sdd.toml`. La CLI ne propose **aucune** valeur par défaut opinionnée — elle structure, vérifie et rend.

## Exigences fonctionnelles

### REQ-QUALITY-GATES01 : Vérification en deux couches sur `sdd task done`
**Étant donné** une tâche avec commande `verify:` définie et une section `[gates].onTaskDone` dans `sdd.toml`
**Quand** le responsable exécute `sdd task done <T-ID>`
**Alors** l'outil exécute d'abord la commande `verify:` (Couche 1) — si elle échoue, abort immédiat, tâche reste `[ ]`
**Et** si Couche 1 passe, exécute en ordre les commandes de `gates.onTaskDone` (Couche 2)
**Et** si une commande avec `required: true` retourne exit ≠ 0 : tâche **non** marquée `[x]`, sortie claire indiquant le gate échoué + stdout/stderr, exit ≠ 0
**Et** rapport par couche : `✔ verify OK (T-XX)` puis `✔ gate: full-test-suite OK` / `✖ gate: web-build ÉCHEC (exit 1)`

### REQ-QUALITY-GATES02 : Gate obligatoire sur `sdd sprint close`
**Étant donné** un sprint actif et une section `[gates].onSprintClose` dans `sdd.toml`
**Quand** le responsable exécute `sdd sprint close`
**Alors** l'outil vérifie : toutes tâches `[x]` (comportement actuel)
**Et** si `gates.requireCleanGitOnSprintClose = true` : exécute `git status --porcelain` et bloque si changements non commités (hors `.gitignore`)
**Et** exécute toutes les commandes de `gates.onSprintClose` dans l'ordre
**Et** si une validation échoue : **abort** fermeture, `SPRINT.md` et `SPRINTS-ARCHIVE.md` non modifiés, détail duFailure affiché

### REQ-QUALITY-GATES03 : Règles d'impact croisé basées sur `git diff`
**Étant donné** des `gates.impactRules` définis dans `sdd.toml`
**Quand** `sdd task done <T-ID>` s'exécute (après Couche 1 OK)
**Alors** l'outil obtient la liste des fichiers modifiés : `git status --porcelain` (staged + unstaged + untracked non ignorés)
**Et** évalue chaque règle :
  - Si `"only": true` : s'applique **seulement si tous** les fichiers modifiés matchent `match` (ex: docs-only). Si `"skipDefaultOnTaskDone": true`, omet `onTaskDone` et exécute uniquement sa liste `run`.
  - Si `"only": false` (défaut) : s'applique si **au moins un** fichier modifié match `match`, ajoute ses commandes `run` (dédupliquées) à l'exécution.
**Et** affiche en console quelles règles se sont activées et par quels fichiers.

### REQ-QUALITY-GATES04 : Nouvelles règles statiques dans `sdd lint`
**Étant donné** la section `[lintRules]` dans `sdd.toml` avec `noExistenceOnlyVerify` et `ucTestTraceability`
**Quand** `sdd lint` s'exécute
**Alors** règle `no-existence-only-verify` (niveau `off|warn|error`) :
  - Détecte tâches dans `docs/SPRINT.md` dont `--verify` ne contient **que** des vérifications d'existence (`test -f`, `test -d`, `[ -f ...]`) sans commande de build/test/lint (`dotnet`, `npm`, `pytest`, `docker compose config`, etc.)
  - Signale l'ID de la tâche et suggère d'ajouter une vérification exécutable.
**Et** règle `uc-test-traceability` (niveau `off|warn|error`, config `testsPath` défaut `tests/`) :
  - Pour chaque `UC-*` référencé dans tâches `[x]` ou `SPRINTS-ARCHIVE.md`, cherche dans `testsPath` au moins une occurrence de l'identifiant (accepte tiret ou underscore : `UC-AUTH-01` / `UC_AUTH_01`).
  - Signale les `UC-*` clos sans traçabilité dans la suite de tests.

### REQ-QUALITY-GATES05 : Phase QA formelle et blocage `epic close`
**Étant donné** la section `[qa]` dans `sdd.toml` avec `blockingSeverities` (défaut `["P0","P1"]`) et `findingsFile` (défaut `docs/QA_FINDINGS.md`)
**Quand** le responsable utilise les commandes QA
**Alors** `sdd qa start --scope "<desc>"` : crée/initialise `docs/QA_FINDINGS.md` avec itération active
**Et** `sdd qa add --severity <P0|P1|P2> --title "<titre>" [--epic <EPIC-ID>] [--ref <UC-ID>]` : ajoute constatation `DISC-NNN` auto-incrémenté, état `open`
**Et** `sdd qa resolve <DISC-ID> --commit <hash> [--note "<note>"]` : marque `resolved` avec commit de résolution
**Et** `sdd qa status` : affiche résumé ouverts/résolus groupés par sévérité
**Et** `sdd qa close` : ferme itération active **seulement si** aucun constatation `open` en `blockingSeverities`
**Et** `sdd epic close <EPIC-ID>` : **bloque** si constatations `DISC-*` `open` en `blockingSeverities` associés à cette épique (ou globaux sans épique)
**Et** `sdd status` : inclut `qa: { active: true/false, openP0: N, openP1: N, openP2: N, resolved: N }`

## Phases

| Phase | Contenu | Jalon visible | Statut |
|-------|---------|---------------|--------|
| P1 | Schéma `sdd.toml [gates]` + F1 (`task done` deux couches) + test T56 | `sdd task done` exécute verify + gates.onTaskDone, bloque si gate requis échoue | **approuvée 06/12** |
| P2 | F2 (`sprint close` + `requireCleanGitOnSprintClose` + `onSprintClose`) + test T57 | `sdd sprint close` bloque si git dirty ou gate échoue, rollback archivage | [À RATIFIER] |
| P3 | F3 (moteur `impactRules` + glob matching + déduplication) + test T58 | `docs-only` skip onTaskDone ; `shared-contracts` ajoute builds dédupliqués | **approuvée 06/12** |
| P4 | F4 (règles `no-existence-only-verify` + `uc-test-traceability` dans `sdd lint`) + tests T59,T60 | `lint` détecte verify faible + UC sans test traceable | **approuvée 06/12** |
| P5 | F5 (module `Qa.cs` + `sdd qa *` + blocage `epic close` + `status` QA) + tests T61,T62 | Cycle QA complet ; `epic close` bloqué par P0/P1 ; `status` montre QA summary | **approuvée 07/12** |
| P6 | Documentation (`README.md`, exemples `sdd.toml`, manuels FR/EN/ES) + dogfooding | `sdd lint` propre sur sdd-kit avec config gates activée | **approuvée 07/12** |

## Décisions

- **D1** Configuration dans `sdd.toml` (pas `sdd.config.json`) — cohérent avec `TomlLite.cs`, architecture zéro-dépendance, parsing TOML existant — **RATIFIÉE 06/12/2026**
- **D2** Rétrocompatibilité stricte : sections optionnelles, absence = comportement actuel inchangé, pas de valeurs par défaut opinionnées — **RATIFIÉE 06/12/2026**
- **D3** Implémentation incrémentale en 6 phases atomiques (P1→P6) avec tests à chaque paso, dogfooding activé dès P1 — **RATIFIÉE 06/12/2026**
- **D4** Commande `epic close` comme nouvelle sous-commande `sdd epic close <EPIC-ID>` (une épique aborde plusieurs sprints, ne doit pas dépendre de `sdd sprint`) — **RATIFIÉE 06/12/2026**

## Impacts

- **Sur `TomlLite.cs`** : extension du parser pour sections `[gates]`, `[lintRules]`, `[qa]` (tableaux d'objets, booléens, chaînes)
- **Sur `Agile.cs`** : `TaskDone` (couche 2 gates), `SprintClose` (git clean + onSprintClose), nouveau `ImpactEngine`, `EpicClose` (blocage QA)
- **Sur `Lint.cs` / `Agile.LintRun`** : deux nouvelles règles configurables
- **Nouveau `Qa.cs`** : gestion `DISC-*`, fichier `QA_FINDINGS.md`, commandes CLI
- **Sur `Program.cs`** : dispatch `sdd qa` + `sdd epic close`
- **Sur `Status.cs` / `Agile.StatusRun`** : section QA summary
- **Sur `sdd.toml` du projet `sdd-kit`** : activation dogfooding P1 (`onTaskDone = ["dotnet run --project tests/Sdd.Tests"]`)

## Notes croisées

- SPEC-SPRINT (v1.6) : `sdd sprint close` existe — F2 l'étendra sans casser l'existant
- SPEC-OUTIL-SDD (v1.2) : Annexe A normative — `sdd status` extension QA doit préserver format byte-identique sans sprint/QA actif
- Doctrine règles #11–#14 : séparation identifiants, audit avant affirmation, mémoire volatile — `QA_FINDINGS.md` suit doctrine #14 (fichier committé, pas dans AGENT_STATE)
- Dogfooding : `sdd-kit` s'utilise lui-même — gates activés sur le repo dès P1 valident l'approche

## Limitations connues

- Exécution séquentielle uniquement (pas de parallélisme gates) — choix de déterminisme
- `impactRules` : matching glob simple (pas regex complet) — suffisant pour patterns `docs/**`, `src/**/Abstractions/**`
- `uc-test-traceability` : heuristique basée sur occurrence d'identifiant dans fichiers de test — pas d'analyse AST
- Un seul fichier `QA_FINDINGS.md` par projet (pas multi-équipes) — v1 scope-boxed
- `epic close` : ne gère pas les épique sans ID (héritage classic) — seulement mode agile