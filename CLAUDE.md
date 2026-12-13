# Büyücü Arena

Online, third-person, free-for-all wizard arena. Unity 6.3 LTS (URP), C#, Fish-Networking 4.7.4 (server-authoritative + client-side prediction), Steamworks.NET with vendored FishySteamworks. Solo developer; the project doubles as a portfolio piece.

- Design spec: `docs/superpowers/specs/2026-11-29-buyucu-arena-design.md`
- Plans (phase 1 = 6 plans, each written after the previous one lands): `docs/superpowers/plans/`
- Execution ledger per plan: `.superpowers/sdd/<plan-name>/progress.md` (git-ignored; trust it and `git log` after compaction)

## Talking to the developer

Speak Turkish. The developer does not remember the Unity editor: do the work in code, and when a manual step is unavoidable (play tests, installs, sign-ins) give numbered, click-by-click steps.

## Commands

- Tests (Unity Editor must be closed): `powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1`
- Regenerate scenes, in this order (same command, different `-executeMethod`): `BuyucuArena.Editor.UiAssetBuilder.Build` (PanelSettings + theme), `BuyucuArena.Editor.MainMenuSceneBuilder.Build` (offline `MainMenu` scene, NetworkManager, build list), `BuyucuArena.Editor.ArenaDevSceneBuilder.Build` (player prefab + online `Arena_Dev` scene): `Unity.exe -batchmode -nographics -quit -projectPath C:\Dev\BuyucuArena -executeMethod <method> -logFile Logs/build-scene.log`
- Windows build → `Builds/Windows/`: same, with `-executeMethod BuyucuArena.Editor.BuildScript.BuildWindows`
- Unity: `C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe`

## Conventions

- Code under `Assets/_Project/`, namespace `BuyucuArena.*`, English code/commits, Turkish player-facing text.
- Game rules in plain C# with EditMode tests; MonoBehaviours/NetworkBehaviours stay thin.
- Gameplay is decided on the server; predicted state only changes inside `[Replicate]` and is restored in `[Reconcile]`.
- Scenes and prefabs are built by editor scripts (`Assets/_Project/Scripts/Editor/*Builder.cs`); never hand-edit `.unity`/`.prefab` YAML.
- Every third-party package or asset goes in `CREDITS.md` with its license.
- Work on a branch per plan (`plan-N-…`), never directly on `main`. Push to the private origin; merging into `main` needs the developer's OK.

## Orchestration

The main session runs **Opus 5.5 as conductor**: it brainstorms with the developer, writes specs and plans, routes each task to a worker, reviews results and makes the final call. Workers execute. Routing follows the developer's global `agent-orchestration` skill, mapped to this project:

| Work in this project | Worker | How |
|---|---|---|
| Planning, specs, task breakdown, final decisions | Opus 5.5 (main session) | — |
| Review after each task, end of each plan, before merge | `code-reviewer` agent (Opus) | `Agent` with `subagent_type: "code-reviewer"` |
| Mid-level Unity work: HUD, menus, editor builders, pure-C# rules + tests following existing patterns | `unity-implementer` agent (Sonnet) | `Agent` with `subagent_type: "unity-implementer"` |
| Mid-level gameplay systems that follow existing patterns (spell data, damage, stocks, XP) | GPT Sol 6.1 | Codex `-m gpt-6.1-sol --sandbox workspace-write` (see `codex-cli` skill) |
| Senior systems: netcode, prediction/reconcile, lag compensation, anti-cheat, dedicated server, matchmaking | GPT Astra | Codex `-m gpt-6-astra --sandbox workspace-write` |
| Frontend feel: VFX/shaders, hit-feel (hit-stop, shake), animation state machines | Sonnet 5.5 | `Agent` with `subagent_type: "unity-implementer"` (Sonnet) |
| Visual design: UI layout, HUD look, art direction | Sonnet 5.5 + `ui-ux-pro-max` skill | `Agent` with `model: "sonnet"`, told to load `ui-ux-pro-max` |
| Concept art, icons, textures | GPT Astra (image generation) | Codex `-m gpt-6-astra` |
| Hard-to-reverse architecture choice the conductor is unsure about | Opus subagent + Astra debate | `agent-orchestration` → Debate |
| Simple data cleanup (CSV/JSON balancing tables, renames) | Haiku or Luna by remaining limit | `agent-orchestration` → Choosing Haiku or Luna |
| Simplest jobs: web searches and page lookups, downloads, file moves/sorting, quick fact checks | Haiku 5.5 | `Agent` with `model: "haiku"` |

Rules:
- Token budget (developer's call, 2026-12-10): Opus subagents are not used for effects, feel, animation or design work; those go to Sonnet. Opus stays the conductor and the code-reviewer. The simplest jobs, web searches included, go to Haiku; Sonnet is for work that needs some judgment.
- One worker per set of files at a time; workers never push, merge or switch branches.
- Every worker result is checked by the conductor (diff + `tools/run-tests.ps1`) and by `code-reviewer` before the task counts as done. Things only a human can see (feel, visuals, Steam with two PCs) go to the developer as a numbered play-test.
- Unity can only be driven by one process at a time: never run batch Unity or tests while the developer has the editor open, and never let two workers run Unity in parallel.
- Name the model that did each piece when reporting to the developer.
