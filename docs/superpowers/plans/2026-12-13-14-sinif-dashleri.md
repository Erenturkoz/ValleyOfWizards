# Plan 14: Class dashes

> **For agentic workers:** executed subagent-driven with the routing in `CLAUDE.md`. Codex workers do not run Unity or git; the conductor builds, tests and commits. Steps use checkbox syntax.

**Goal:** Every class has its own dash, with its own movement, effect, sound, animation and HUD indicator.

**Architecture:** `NetworkPlayerMotor` keeps predicting the movement, but reads its numbers from one `DashDefinition` asset per class and its charges from a plain C# `DashState` that is fully restored in `[Reconcile]`. A new `PlayerDash` NetworkBehaviour holds everything that is not movement: the server-only fire trail and earth slam, and the cosmetic events every client sees.

**Tech Stack:** Unity 6.3, C#, Fish-Networking 4.7.4 (30 ticks per second), UI Toolkit, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-13-12-hareket-enerji-dash-agac-design.md` §5 (approved 2026-12-13).

## Global Constraints

| Kit | Class | Distance | Duration | Cooldown | Charges | Special |
|---|---|---|---|---|---|---|
| 0 | Ateş | 5 m | 0.20 s | 2.0 s | 1 | fire trail, 1.5 s, sets others on fire |
| 1 | Buz | 7.5 m | 0.40 s | 2.2 s | 1 | can be steered slightly: at most 90°/s |
| 2 | Fırtına | 4.5 m | one tick | 2.4 s | 1 | blink; stops in front of solid things |
| 3 | Su | 3.5 m | 0.20 s | 2.4 s per charge | 2 | charges refill one after the other |
| 4 | Toprak | 3.5 m | 0.25 s | 2.5 s | 1 | landing slam: 2.5 m, 12 damage, knockback 5 |

- No dash blocks damage. A dash costs no energy. It ends a running knockback; it cannot start while frozen or stunned (both as today).
- One dash per airtime for every class; Water's second charge cannot be used in the same airtime.
- The client predicts movement only. The server alone decides trail and slam. Predicted state changes only inside `[Replicate]` and is restored in `[Reconcile]`.
- The trail never burns its owner and gives no XP. The slam gives XP like a normal hit.
- The real distance equals the table at 30 and 60 ticks per second, also when the duration is not a whole number of ticks.
- Ids and byte values of elements, statuses, spells and zones do not change; new ones are appended. English code, Turkish player text. No hand edits to `.unity`/`.prefab`.

## Review Focus

1. Pressing again while the first dash still runs (Water double tap), or just before the cooldown ends: the press must not be lost. (Task 1)
2. Blinking into a wall, corner, crate, low step, off a ledge, or while touching a wall: never inside or behind geometry, never a lost charge with a broken position. (Task 1)
3. A modified client sending early or skipped-ahead ticks: no extra dash; an honest one under jitter is not refused. (Task 1)
4. Frozen, stunned or killed during a dash: no slam, no further trail, no resumed dash after the lock. (Task 1)
5. Effects on a host, on the owner and on remote clients: exactly one per dash, none on replay. (Tasks 1 and 2)

---

### Task 1: Dash rules, movement and server effects (GPT Astra)

**Files** (under `Assets/_Project/`):
- Create: `Scripts/Runtime/Movement/DashDefinition.cs`, `DashState.cs`, `DashChargeClock.cs`; `Scripts/Runtime/Player/PlayerDash.cs`; `Scripts/Editor/DashAssetBuilder.cs`; `Tests/EditMode/Movement/DashStateTests.cs`, `DashChargeClockTests.cs`, `DashAssetTests.cs`
- Delete: `DodgeState.cs`, `ServerDodgeGate.cs` and their tests and metas, once replaced. Remove `DodgeDistance`, `DodgeDuration`, `DodgeCooldown` from `MovementSettings`.
- Modify: `Scripts/Runtime/Player/NetworkPlayerMotor.cs`, `Spells/SpellKit.cs` (`public DashDefinition Dash;`), `Scripts/Editor/SpellAssetBuilder.cs`, `PlayerPrefabBuilder.cs`, tests that construct changed types

**Interfaces (produces):**
- `enum DashKind : byte { Dash, Slide, Blink }`
- `DashDefinition : ScriptableObject`: `Kind`, `Distance`, `DurationSeconds`, `CooldownSeconds`, `int Charges`, `SteerDegreesPerSecond`, `TrailZone` (ZoneDefinition or null), `TrailSpacing`, `SlamRadius`, `int SlamDamage`, `SlamKnockback`, `SlamElement`. Assets `Assets/_Project/Dashes/{Fire,Frost,Storm,Water,Earth}Dash.asset`.
- `struct DashChargeClock`: one `uint FullAtTick` plus a "never used" state; `int Available(uint tick, int charges, uint cooldownTicks, uint toleranceTicks = 0)`, `bool TrySpend(...)`, `float NextChargeFraction(...)`. Spending sets `FullAtTick = max(tick, FullAtTick) + cooldownTicks`. Wrap-safe. The server keeps a second one on its own clock with the tolerance.
- `DashState`: current dash (start tick, direction), charge clock, press buffer (0.15 s); every field in `ReconcileData`.
- `NetworkPlayerMotor`: `int DashCharges`, `int MaxDashCharges`, `float DashRechargeFraction` (0 = just spent, 1 = full), `float DashRechargeSeconds` until the next charge; owner only, no allocation
- `PlayerDash`: `static event Action<PlayerDash, byte, Vector3, Vector3> DashStarted` (kit, from, to), `static event Action<PlayerDash, Vector3, float> DashSlammed` (point, radius), reset like `SpellWorld`'s static events. The owner raises `DashStarted` from its live tick; everyone else gets it by RPC that excludes the owner. `DashSlammed` comes from the server for everyone.
- Zone kind 4 `FireTrail`, "Ateş İzi": radius 1 m, 1.5 s, 0 damage, pulses `Burning` every 0.25 s

- [ ] **Step 1: Write the failing tests**
  - `DashChargeClockTests`: one charge, 60 ticks: spent at 100 → 0 available at 159, 1 at 160. Two charges, 72 ticks: both spent at 100 and 106 → 0 at 171, 1 at 172, 2 at 244. Tolerance 6 accepts at 154 and refuses at 153, and repeated early use does not add up (ten dashes take at least 9 cooldowns minus one tolerance). Wrap-around near `uint.MaxValue` works. A fresh clock is full.
  - `DashStateTests`: the summed per-tick movement equals the definition's distance within 1 mm for all five classes at 30 and 60 Hz; steering never exceeds 90°/s and never changes the speed, and is 0 for other classes; a press buffered during a dash starts the next one on the first free tick when a charge is ready; the buffer expires after 0.15 s; cancel keeps the charge spent, clears the buffer and the dash does not resume; snapshot and restore reproduce the same following ticks.
  - `DashAssetTests`: the table above from the real assets; each of the five real kits has its own dash; zone 4 is exactly as described; zones 1 to 3 unchanged.
- [ ] **Step 2: Rules, assets, builders.** The definition comes from the kit in `PlayerCaster.Kit`. An unknown kit falls back to kit 0.
- [ ] **Step 3: Motor.** Replace the dodge with `DashState`; keep today's jump priority, air charge, ledge, exit-speed and turn rules. The server checks its own clock at the moment a dash really starts, because a buffered press starts later than it was sent.
- [ ] **Step 4: Blink.** Inside the same tick: sweep the controller's capsule along the direction, stop a skin width before the nearest solid collider other than its own, step over anything up to the controller's step offset, never end inside a collider, zero vertical velocity. No direction free → the player stays and the charge is still spent. It must give the same result on replay.
- [ ] **Step 5: Server effects in `PlayerDash`.** Trail: one zone at the start and one per `TrailSpacing` (1.25 m) actually travelled, put on the floor found at most 3 m below with `SpellWorld.IsGround`; none over a void. Slam: once, when an Earth dash ran its full time and the player is alive; hits like a spell area (no self hit, each victim once, normal hit for XP and reactions) and breaks crates in range.
- [ ] **Step 6:** Conductor builds, tests, commits `feat: class dashes`.

### Task 2: Look, sound, animation and HUD (Sonnet 5.5; after Task 1 is green and reviewed)

**Files:** `Scripts/Runtime/Feedback/DashVisuals.cs`, a dash effect builder part of `FeedbackAssetBuilder`, `PlayerAnimationDriver`, `CharacterMotionSampler`, `CharacterAnimatorBuilder`, `CombatSounds`, `SoundEvent` (append only), `AudioAssetBuilder`, HUD (`HudScreen`, new `DashIndicatorModel` and view, `Hud.uxml`/`.uss`), `MenuCaptureSamples`, `SceneSnapshot`, `CREDITS.md`, sound docs, matching tests.

- [ ] One effect per class, recognisable without colour: fire flare plus a burning trail (zone 4 visual), ice streak with shards along the floor, lightning at both ends with a thin arc, water splash, dust plus a ground crack at the slam. Pooled. All axes of a particle velocity module use the same curve mode (a test guards this).
- [ ] The body disappears for the blink instead of sliding 4.5 m across the screen, for the owner and for others.
- [ ] Animation per class. Others' dash animation starts from `PlayerDash.DashStarted`, not from guessed speed; remove the dodge guess from the sampler.
- [ ] Sounds: five dash sounds and the slam. 3D for others; the owner hears its own without delay.
- [ ] HUD: dash indicator beside the spell slots with the key "Shift", the cooldown sweep, and one pip per charge (two for Water). No allocations per frame.
- [ ] Check with UI screenshots and rendered arena pictures.

### Task 3: Verify and hand over (conductor)

- [ ] Builders, all EditMode tests (`failed=0`), `code-reviewer` after each task, fixes.
- [ ] Windows build, zip, push `plan-14-sinif-dashleri`, numbered play-test.
