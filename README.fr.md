# sdd — SDD-Kit CLI

**Le Spec-Driven Development, rendu exécutable.** Un pack de doctrine + une CLI qui transforme la méthodologie SDD en infrastructure : templates canoniques, arbitre de règles, mémoire du repo, briefs d'agents bornés et onramp brownfield. Tout projet qui suit l'outil obtient le SDD gratuitement ; tout projet qui s'en écarte le sait immédiatement.

Spec : `docs/specs/SPEC-OUTIL-SDD.md` (v1.1, FR) · Licence MIT · outil `dotnet` .NET 10 · **zéro dépendance NuGet** (BCL seul).

> **Manuels** : [Manuel en Français](docs/MANUAL.fr.md) · [English Manual](docs/MANUAL.md) · [Manual en Español](docs/MANUAL.es.md) · [`README.md`](README.md) · [`README.es.md`](README.es.md).

![Flux SDD-Kit v1.3 (FR)](docs/assets/infographic-fr.jpg)

## Pourquoi les équipes adoptent `sdd-kit`

> [!IMPORTANT]
> **Les agents IA produisent du code vite — mais les décisions restent enfouies dans des chats privés et un « terminé » masque souvent des mocks, des tests ignorés ou un build cassé.**
> **`sdd-kit` transforme la discipline d'ingénierie en infrastructure dans le dépôt :** chaque tâche exige une vérification exécutable, chaque décision est tracée dans Git et aucun sprint ni aucune épique ne se clôture si les Quality Gates échouent ou si des anomalies QA P0/P1 restent ouvertes. **100 % local, zéro SaaS, zéro dépendance externe et compatible avec les outils IA déjà utilisés par votre équipe.**

| Pilier | Ce que gagne votre organisation |
|---|---|
| **Vrais Quality Gates (zéro faux « terminé »)** | `sdd task done` impose deux couches (`verify:` + `onTaskDone` & `impactRules`) ; `sdd sprint close` exige un git propre + `onSprintClose` ; `sdd epic close` bloque sur `P0`/`P1` ouverts en QA ; `noExistenceOnlyVerify` détecte les faux tests `test -f`. |
| **Mémoire institutionnelle dans Git** | Specs, décisions ratifiées par l'humain, sprints, constats QA et traçabilité `REQ ↔ commit ↔ test` vivent en Markdown versionné — jamais perdus entre deux développeurs ou sessions IA. |
| **Adoption Brownfield dès le jour 1** | `sdd adopt` audite les dépôts existants (routes orphelines, mocks/TODO, liens morts, métriques contradictoires) et génère un backlog exploitable sans rien réécrire. |
| **Agnostique IA & trilingue** | **Serveur MCP natif (`sdd mcp`)** + règles générées pour **GitHub Copilot, Claude Code, Cursor et Antigravity** (`sdd harness`), en modes **Classique & Agile** et en **FR / EN / ES**. |
| **Validation Sécurité & Achats facilitée** | **Licence MIT**, **100 % local**, **zéro télémétrie / zéro SaaS** (le code ne quitte jamais votre réseau), **zéro dépendance NuGet** et binaires autonomes macOS/Linux/Windows + CI/CD. |

**Pilote d'une semaine sans friction :** lancez `sdd init` (ou `sdd adopt` sur un dépôt existant) → `sdd harness all` → activez `sdd-lint` en CI, et mesurez combien de régressions les gates interceptent avant PR/production.

Construite empiriquement sur plus de 50 sessions agent↔responsable : l'intention vérifiable avant le code, des décisions datées et statutées, des commits atomiques, un backlog anti-oubli, un fichier de mémoire du repo, des tâches bornées et une couche d'honnêteté (aucune fausse confirmation). La doctrine vit dans le repo, se défend en CI et se transmet sans apprentissage.

## Modes et langues

- **Deux modes** (`[projet] mode = "classic" | "agile"` dans `sdd.toml`, défaut `classic`) :
  - **Classique** (`--mode classic`) : spécifications formelles `docs/specs/SPEC-*.md` (`REQ-*`, phases, `sdd decide`/`trace`).
  - **Agile** (`--mode agile`) : épiques légères `docs/epics/EPIC-*.md` (cas d'usage `UC-*` intégrés), `docs/BACKLOG.md`, sprint actif commité `docs/SPRINT.md`, tâches vérifiables `T-XX` (`sdd backlog` / `sdd sprint` / `sdd task`) et lint allégé `SDD-A001..A004`.
- **Trois langues** (`[projet] lang = "en" | "fr" | "es"`, défaut `en`) :
  - `sdd init --projet <nom> --lang fr|en|es [--mode classic|agile]`
  - `sdd adopt --projet <nom> --lang fr|en|es [--mode classic|agile]`
  - Doctrines (`DOCTRINE.{fr,en,es}.md`), templates et arbitre de règles prennent en charge FR, EN et ES.

## Commandes

| Commande | Ce qu'elle fait |
|---|---|
| `sdd init --projet <nom> [--lang fr\|en]` | Greenfield : crée `docs/DOCTRINE.md` (verbatim embarqué, langue du projet), `AGENT_STATE.md`, `BACKLOG.md`, `docs/specs/`, le workflow CI et `sdd.toml` |
| `sdd adopt --projet <nom> [--lang fr\|en]` | Onramp brownfield : audite le code existant (routes orphelines, mocks/placeholders, liens morts, fausses confirmations, métriques contradictoires) → chaque constat devient une entrée `BUK-*` ouverte avec origine fichier:ligne |
| `sdd new <FAMILLE>` | Crée `docs/specs/SPEC-<FAMILLE>.md` depuis le template canonique de la langue du projet — toutes les sections, squelette GWT, placeholders, zéro prose inventée |
| `sdd lint [--ci]` | L'arbitre : SDD-L001..L008 + audit des waivers (SDD-WVR) ; les erreurs bloquent la CI, pas les warnings ; `--ci` = sortie condensée + annotations GitHub |
| `sdd status` | Tableau de bord ASCII normatif (compteurs, spec en vol, prochain jalon, alertes) |
| `sdd decide <SPEC> <Dn> "<texte>" --ratifiee [--force]` | Ratifie une décision : met à jour la ligne, bumpe la version mineure, ajoute à l'Historique et crée un commit git atomique. Idempotent : texte identique → no-op |
| `sdd trace <REQ>` | Quels commits mentionnent la REQ (convention commit-msg), phases liées, tâches bornées, statut global |
| `sdd agent-brief <SPEC> <Pn> --pour <agent>` | Génère un prompt auto-suffisant pour un agent borné : périmètre strict, décisions ratifiées incrustées, règles dures, formats de commit/report |

La CLI n'écrit jamais de prose de spec. Squelette, arbitre, trace — les décisions restent humaines.

## Essayer

`examples/hello-sdd/` crée un projet éphémère en deux minutes, affiche le
dashboard et vérifie que sa propre sortie documentée est toujours la vraie :

```bash
bash examples/hello-sdd/demo.sh        # défaut : en
bash examples/hello-sdd/demo.sh fr     # même boucle, artefacts & dashboard FR
bash examples/hello-sdd/demo.sh es     # même boucle, artefacts & dashboard ES
```

## Installation

Nécessite le [.NET 10 SDK](https://dotnet.microsoft.com/download) ou une version ultérieure.

### Via NuGet.org (Recommandé)

Téléchargement public, sans compte, sans authentification :

```bash
dotnet tool install -g sdd
```

Pour mettre à jour vers la dernière version :

```bash
dotnet tool update -g sdd
```

Vérifier l'installation :

```bash
sdd --version
```

### Installation hors ligne (depuis les releases GitHub)

Récupérez `sdd.<version>.nupkg` depuis les [releases GitHub](https://github.com/mavalogic/sdd-kit/releases) et installez-le depuis le dossier qui contient le fichier :

```bash
dotnet tool install -g --add-source . sdd
```