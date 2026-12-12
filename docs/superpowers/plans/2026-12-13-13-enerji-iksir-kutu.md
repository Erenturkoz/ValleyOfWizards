# Plan 13: Energy, potions and breakable crates

> **For agentic workers:** executed subagent-driven with the routing in `CLAUDE.md`. Codex workers do not run Unity or git; the conductor builds, tests and commits. Steps use checkbox syntax.

**Goal:** Spells cost energy, the arena offers health and energy potions, and breakable crates give a little XP.

**Architecture:** Energy is a plain C# state owned by `PlayerCaster`, predicted and reconciled together with the cooldowns. Potions and crates belong to one server-authoritative scene object, `PickupWorld`, whose rules are plain C# and whose state reaches clients (late joiners included) through SyncTypes. Visuals subscribe to its client events.

**Tech Stack:** Unity 6.3, C#, Fish-Networking 4.7.4, UI Toolkit, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-13-12-hareket-enerji-dash-agac-design.md` §4 (approved 2026-12-13).

## Global Constraints

- The server decides casts, pickups, crate breaks, XP and drops. Predicted state changes only inside `[Replicate]` and is restored in `[Reconcile]`.
- Energy: max 100, +10 per second, full on spawn. Cost 6 / 20 / 45. A dash costs nothing. Opponents never receive a player's energy.
- Health potion 40 (4 points, 25 s); energy potion 50 (5 points, 15 s). Dropped potions give 20 health or 25 energy and vanish after 10 s.
- 12 crates, 5 XP each without the catch-up multiplier, 20% drop chance, back after 60 s when nobody stands there.
- No spell or tree node heals.
- Ids and byte values of elements, statuses, spells and zones do not change. English code, Turkish player text. No hand edits to `.unity`/`.prefab`. Third-party assets go in `CREDITS.md`.

## Review Focus

1. Energy at the edge of a cost under latency: the owner sees a cast the server refuses, or the reverse. (Task 1)
2. An energy potion taken while no cast is being sent: the owner's bar must still update. (Task 1)
3. Two players touching one potion on the same tick, a full bar, a dead or spectating player. (Task 2)
4. A crate returning while somebody stands in it; a late joiner seeing the right crates and potions; everything fresh for the next match. (Task 2)
5. More colliders near a large area spell than the overlap buffer holds: no player may be skipped. (Task 2)

---

### Task 1: Energy (GPT Astra)

**Files** (under `Assets/_Project/`):
- Create: `Scripts/Runtime/Spells/EnergyState.cs`, `Tests/EditMode/Spells/EnergyStateTests.cs`, `Tests/EditMode/Spells/EnergyCostAssetTests.cs`
- Modify: `Scripts/Runtime/Player/PlayerCaster.cs`, `Spells/SpellDefinition.cs`, `Spells/ResolvedSpell.cs`, `Spells/SpellResolver.cs`, `Scripts/Editor/SpellAssetBuilder.cs`, and tests whose `ResolvedSpell` construction needs it

**Interfaces (produces):**
- `sealed class EnergyState`: `const float DefaultMax = 100f, RegenPerSecond = 10f, ServerTolerance = 1f`; `float Current`, `float Max`; `void Advance(float seconds)`, `bool CanSpend(float cost, float tolerance = 0f)`, `bool TrySpend(float cost, float tolerance = 0f)`, `float Add(float amount)` (returns what was gained), `void Fill()`, `void Restore(float current)`
- `SpellDefinition.EnergyCost` (int), `ResolvedSpell.EnergyCost`
- `PlayerCaster`: `float Energy`, `float MaxEnergy` (owner or server; 0 for others), `bool CanAfford(int slot)`, `event Action<int> CastRefusedNoEnergy` (local owner, once per press), `bool ServerAddEnergy(float amount)` (false when already full)

- [ ] **Step 1: Write the failing tests**
  - `EnergyStateTests`: starts at 100; 100 − 45 = 55; after 1 s 65; never above max; `TrySpend` with too little returns false and changes nothing; tolerance 1 accepts 19.5 for cost 20 and leaves exactly 0; cost 0 always succeeds; `Add(50)` at 80 returns 20, at 100 returns 0; negative, NaN and infinite inputs change nothing; `Restore` clamps to 0..Max and treats non-finite values as 0.
  - `EnergyCostAssetTests`: FireBolt, IceLance, Lightning, WaterBead and Pebble cost 6; each kit's ultimate costs 45; every other spell costs 20; `SpellResolver.Resolve` carries the cost through unchanged.
- [ ] **Step 2: Implement `EnergyState`, the data field and the resolver.**
- [ ] **Step 3: `PlayerCaster`.**
  - The server's energy advances once per server tick next to `ServerCooldowns`. The owner's predicted energy advances where `_predictedCooldowns` does.
  - In `Simulate`, the energy check comes after the cooldown check; energy is spent only when the cast is accepted, next to `cooldowns.Record`. The server uses `ServerTolerance`, the client 0.
  - `CooldownData` carries the energy; `ReconcileCooldowns` restores it. The owner-only recipient swap in `CreateReconcile` keeps it private.
  - `ServerAddEnergy` marks the reliable reconcile pending, as `ServerTreeEdited` does. Check in FishNet's code that this really reaches an owner who is not casting, and say how in the report.
  - A press on a ready, unlocked slot without enough energy raises `CastRefusedNoEnergy` and neither starts ground aim nor sends a cast.
  - Energy is full after every spawn.
- [ ] **Step 4:** Conductor builds, tests, commits `feat: energy costs for spells`.

### Task 2: Potions and crates (GPT Sol 6.1)

**Files** (under `Assets/_Project/`):
- Create: `Scripts/Runtime/Pickups/PickupRules.cs`, `PickupLayout.cs`, `PickupWorld.cs`, `BreakableCrate.cs`; `Scripts/Editor/PickupSceneBuilder.cs`; `Tests/EditMode/Pickups/PickupRulesTests.cs`, `PickupLayoutTests.cs`; health and ledger tests beside the existing ones
- Modify: `Scripts/Runtime/Combat/Health.cs`, `Player/PlayerCombat.cs`, `Spells/SpellWorld.cs`, `Progression/ProgressionLedger.cs`, `Networking/PlayerSpawner.cs`, `Match/MatchDirector.cs` (only where zones and spells are already cleared), `Scripts/Editor/ArenaDevSceneBuilder.cs`

**Interfaces:**
- Consumes: `bool PlayerCaster.ServerAddEnergy(float amount)` (Task 1, written at the same time)
- Produces:
  - `enum PotionKind : byte { Health, Energy }`
  - `Health.Heal(int amount)` → int gained; `PlayerCombat.ServerHeal(int amount)` → bool
  - `ProgressionLedger.AddFlatXp(int id, float xp)`; `PlayerSpawner.ServerAwardCrateXp(int clientId)`
  - `PickupWorld.Instance`; `ServerBreakCrate(int index, int attackerClientId)`; `ServerResetAll()`
  - client events with static reset like `SpellWorld`: `PotionShown(int key, PotionKind kind, Vector3 position, bool small)`, `PotionHidden(int key)`, `PotionTaken(PotionKind kind, Vector3 position, int clientId)`, `CrateBroken(int index, Vector3 position)`, `CrateRestored(int index, Vector3 position)`

- [ ] **Step 1: Write the failing tests**
  - `PickupRulesTests` (pure, tick-based at 1/60): a taken health point is back after exactly 1500 ticks, an energy point after 900; a drop ends after 600; a crate after 3600, and while blocked it waits, then returns on the first free tick; drop roll below 0.20 drops, 0.20 and above does not; `Reset` makes everything available and removes drops; tick wrap-around works.
  - `PickupLayoutTests`: 4 health points, 5 energy points, 12 crates; potion points keep ≥ 1.5 m from every obstacle footprint and crate; crates do not overlap obstacles; crates keep ≥ 3 m from spawn points and stay out of the training lanes; everything is inside the walls.
  - `Heal`: 100/150 + 40 → 140 and returns 40; 130/150 + 40 → 150 and returns 20; full → 0; dead → 0; amounts ≤ 0 → 0.
  - `AddFlatXp`: a player far below the average level gets exactly 5.
- [ ] **Step 2: Rules and layout.** Ground positions (x, z):
  - Health: (6, 6), (−6, −6), (6, −6), (−6, 6)
  - Energy: (0, 0), (17, 0), (−17, 6), (0, 18), (0, −17)
  - Crates: (16.7, 15), (−12, −13.7), (15, −16.7), (22, 7.7), (−25.7, −4), (6.7, −24), (−2.7, 12), (−10, 2.7), (2.7, −10), (22, −10.7), (10.7, 22), (−24.7, −18); box 1.2 m
  - If one breaks a layout test or sits inside dressing with a collider, move it as little as possible and report it.
- [ ] **Step 3: `PickupWorld`.** A scene NetworkBehaviour on the arena systems object. It syncs an availability mask for points, an intact mask for crates and a list of drops, so late joiners get the full state. While the match is playing the server checks for living players within 1.2 m of an available potion each tick, nearest first; `ServerHeal` or `ServerAddEnergy` returning false leaves the potion there. Dummies and spectators never pick up. No per-tick allocations.
- [ ] **Step 4: Crates and spells.** A projectile that ends on a crate breaks it; a detonating area breaks crates in its radius. Players still take precedence over crates. Burning and other zones do not break crates. A broken crate has no collider on server and clients. Raise the `SpellWorld` overlap buffers so that 10 players, 6 dummies, the obstacles and all crates fit.
- [ ] **Step 5: Scene builder.** `PickupSceneBuilder.ConfigureScene(systems)` places crates and points with plain primitives as placeholder visuals; Task 3 replaces them.
- [ ] **Step 6:** Conductor builds, tests, commits `feat: health and energy potions, breakable crates`.

### Task 3: Look, HUD and sound (Sonnet 5.5; after Tasks 1 and 2 are green)

**Files:** potion and crate prefab builder under `Scripts/Editor/`, `Scripts/Runtime/Feedback/PickupVisuals.cs`, `KayKitImporter.cs`, HUD (`HudScreen`, `HudSlotView`, `HudSlotViewModel`, `Hud.uxml`/`.uss`), `SoundEvent` (append only) and `AudioAssetBuilder`, `MenuCaptureSamples`, `CREDITS.md`, sound docs, matching tests.

- [ ] Bottles from `KayKit_Dungeon_Pack_1.1_FREE` (CC0) through the importer; red health and blue energy through copied materials. They turn slowly, bob, and carry a coloured ground light readable from 25 m. Small drops are visibly smaller.
- [ ] Crates and barrels from the same pack; break burst with wood pieces; return with a short fade-in.
- [ ] Blue energy bar under the health bar with its number. A slot that cannot be afforded turns pale blue, distinct from cooldown and locked. `CastRefusedNoEnergy` flashes the bar and plays a short dry sound.
- [ ] Sounds: health potion, energy potion, crate break, no energy.
- [ ] Effects are pooled; HUD updates do not allocate per frame.
- [ ] Check with UI screenshots and a rendered arena picture.

### Task 4: Verify and hand over (conductor)

- [ ] Builders, all EditMode tests (`failed=0`), `code-reviewer` after each task, fixes.
- [ ] Windows build, zip, push `plan-13-enerji-iksir-kutu`, numbered play-test.
