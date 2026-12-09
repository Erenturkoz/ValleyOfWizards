# Plan 7 — Skill Ağacı, Level 20, Yeni Slotlar ve HUD: Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the locked Z/X level picks with a per-class skill tree (points per level, take/release, 5 s cooldown on changed slots), raise the level cap to 20, add Q/E/F slots, add 2 new spells per class and a new HUD with the tree screen.

**Architecture:** Tree rules are plain C# (`BuyucuArena.Progression`), data is ScriptableObjects built by editor builders, the server owns tree state (one `SyncVar<ulong>` bit mask per player) and clients only send take/release requests. The caster grows from 4 to 6 slots; HUD and tree screen are UI Toolkit in the existing `Common.uss` language.

**Tech Stack:** Unity 6.3 URP, C#, FishNet 4.7.4, UI Toolkit, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-07-07-skill-agaci-ve-hud-design.md`

## Global Constraints
- Max level **20**; skill points = `level - 1` (level 2 → 1 point … level 20 → 19).
- Slots: 0 Sol tık, 1 Sağ tık (always), 2 **Q at level 3**, 3 **E at level 7**, 4 **F at level 12**, 5 **R ultimate automatic at level 15** (no points).
- Every tree node is a choice between **two options**; a lower node needs the node above it taken; Q/E/F columns start with a **spell choice node** (≥2 candidates); a spell may occupy only one slot.
- Releasing a node releases every node below it in that column and refunds their points; changing a slot's spell clears that column's upgrades.
- Any slot whose resolved spell changes (spell or numbers) gets a cooldown of **max(current remaining, 5 s)**. No sequence (take→release→take, open/close the screen, swapping between slots) may skip it.
- Level, points and tree survive death; the tree can be edited while dead.
- Power per level is **half** of Plan 4's step (stats tables stretched to 20 entries); the power-floor rule stays (floor gap is the implementer's call, default 3).
- Tree screen: **Tab** toggles; while open the player can still move but cannot aim or cast; the cursor is free.
- New spells use only existing kinds (`Projectile`, `GroundArea`, multi-projectile via modifiers, statuses, zones). Names: Ateş **Kıvılcım**, **Lav Gölü**; Buz **Kar Fırtınası**, **Buz Saçması**; Fırtına **Hortum** (pulls: negative knockback), **Statik Yağmur** (delayed area, Stunned).
- Server decides everything; predicted state only changes inside `[Replicate]`; Turkish player text, English code; scenes/prefabs only via builders; every new third-party asset in CREDITS.md (icons are project-made, no entry).

## Review Focus
1. Releasing a node whose slot is on cooldown, then retaking it → cooldown must stay ≥ the 5 s rule (Task 1 test `Release_Then_Retake_KeepsCooldown`; Task 3 server test).
2. A client sending take/release for a node of another class, an out-of-range id, or with no points → server ignores it, state unchanged (Task 3 test).
3. Level reaches a slot unlock while the tree is open / player is dead → slot appears on respawn and HUD updates without reopening (Task 3 + Task 5 play-test).
4. Match end / return to lobby → trees, points and 6 slots reset for the next match (Task 3 test `Reset_ClearsTree`).
5. Late joiner / spectator sees other players' resolved spells (visuals) correctly from the SyncVar (Task 3 play-test).

---

### Task 1: Skill tree and level-20 rules (pure C#) — GPT Sol 6.1

**Files:**
- Create: `Assets/_Project/Scripts/Runtime/Progression/SkillTreeRules.cs`, `SkillTreeState.cs`
- Modify: `ProgressionRules.cs`, `ProgressionSettings.cs` (20-entry tables, `UltimateLevel = 15`, slot unlock levels), remove `PickBook.cs` use from rules (keep file until Task 3 deletes it)
- Test: `Assets/_Project/Tests/EditMode/Progression/SkillTreeRulesTests.cs`, update existing progression tests to 20 levels

**Interfaces (Produces):**
- `readonly struct SkillNode { byte Id; byte Column; byte Row; byte OptionCount = 2; }` and `sealed class SkillTreeLayout(SkillNode[] nodes)` — node ids 0..63, column = slot 0..4.
- `struct SkillTreeState { ulong Taken; ulong OptionBits; }` (bit n of `Taken` = node n taken, bit n of `OptionBits` = option 1 chosen).
- `static class SkillTreeRules`:
  - `int PointsAt(int level)`; `int SpentPoints(SkillTreeState s)`; `bool SlotUnlocked(int slot, int level)`
  - `bool TryTake(SkillTreeLayout layout, ref SkillTreeState s, byte node, byte option, int level)`
  - `bool TryRelease(SkillTreeLayout layout, ref SkillTreeState s, byte node)` (cascades down the column)
  - `int ChangedSlots(SkillTreeLayout layout, SkillTreeState before, SkillTreeState after)` → bit mask of slots 0..4
  - `float CooldownAfterChange(float remaining, float lockSeconds = 5f)` → `Mathf.Max(remaining, lockSeconds)`
- `ProgressionRules`: `MaxLevel = 20`, `UltimateLevel = 15`, `int[] SlotUnlockLevels = {1,1,3,7,12}`.

- [ ] **Step 1: Write failing tests** — `PointsAt(1)==0`, `PointsAt(20)==19`; `SlotUnlocked(2,2)==false`, `(2,3)==true`, `(3,7)`, `(4,12)`; `TryTake` fails without points, without the node above, with option ≥ 2; taking both options of one node impossible (second take changes option, costs nothing extra); `TryRelease` of row 0 releases rows 1..n and refunds; `ChangedSlots` flags only touched columns; `Release_Then_Retake_KeepsCooldown`: `CooldownAfterChange(CooldownAfterChange(0,5)-1,5)==5`; XP table strictly increasing for 20 levels; stats per level step = half of Plan 4's.
- [ ] **Step 2: Run tests** (`powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-tests.ps1`) — expect FAIL.
- [ ] **Step 3: Implement** the types above; extend settings tables to 20 entries (XP curve so a strong player reaches 18–20 in the default match length; implementer documents the curve in the commit message).
- [ ] **Step 4: Run tests** — expect PASS (all suites).
- [ ] **Step 5: Commit** `feat: add skill tree rules and level 20 progression`

### Task 2: Tree data, new spells and builders — GPT Sol 6.1

**Files:**
- Create: `Assets/_Project/Scripts/Runtime/Spells/SkillTreeAsset.cs` (ScriptableObject: per column the candidate spell ids and per node two `SpellModifier`s), `Assets/_Project/Scripts/Editor/SkillTreeBuilder.cs`
- Modify: `SpellKit.cs` (add `SkillTreeAsset Tree`; drop `PickOptions` after Task 3), `SpellAssetBuilder.cs` (6 new `SpellDefinition`s on the next free ids after the existing catalog; existing ids never change), `ElementVisualsBuilder.cs`/`FeedbackAssetBuilder*.cs` (visuals for the new spells reusing existing systems, tinted)
- Test: `Assets/_Project/Tests/EditMode/Spells/SkillTreeAssetTests.cs`

**Interfaces:**
- Consumes: Task 1 `SkillNode`, `SkillTreeLayout`.
- Produces: `SkillTreeAsset.BuildLayout() : SkillTreeLayout`; `bool TryGetOption(byte node, byte option, out SpellModifier mod)`; `byte[] Candidates(int column)`; `byte SpellFor(int column, SkillTreeState s)` (0 = empty); asset paths `Assets/_Project/Spells/Trees/{Fire,Frost,Storm}Tree.asset`.

- [ ] **Step 1: Write failing tests** — each class tree: Sol/Sağ columns ≥3 rows; Q/E/F columns start with a spell-choice node whose candidates (≥2) are valid catalog ids; no spell is a candidate in two columns of the same tree; all 36 Plan 4 modifiers are used at least once; every new spell's numbers are within the min–max of existing spells of its kind; total nodes per tree > 19 (points never cover everything).
- [ ] **Step 2: Run tests** — FAIL.
- [ ] **Step 3: Implement** asset + builder (idempotent, called from `ArenaDevSceneBuilder` like the other spell builders); new spells: Kıvılcım (Projectile, 3-shot spread via base modifier, low damage), Lav Gölü (GroundArea + Burning Ground zone), Kar Fırtınası (GroundArea, Chilled), Buz Saçması (Projectile multi-shot, Frost), Hortum (GroundArea, negative knockback = pull, Wind), Statik Yağmur (GroundArea, delay ≥0.8 s, Stunned, Lightning). Guest candidates per spec §4 table.
- [ ] **Step 4: Run tests + regenerate** (`UiAssetBuilder`, `MainMenuSceneBuilder`, `ArenaDevSceneBuilder` per CLAUDE.md) — PASS, builders clean.
- [ ] **Step 5: Commit** `feat: add skill tree assets and six new spells`

### Task 3: Networked tree, 6 slots, cooldown lock, input — GPT Astra

**Files:**
- Modify: `Runtime/Player/PlayerProgression.cs` (replace `_firePicks/_frostPicks/_stormPicks` + `RequestPick` with `SyncVar<ulong> TreeTaken`, `SyncVar<ulong> TreeOptions`, `[ServerRpc] RequestTake(byte node, byte option)`, `[ServerRpc] RequestRelease(byte node)`, `event Action TreeChanged`), `PlayerCaster.cs` (`FixedSlotCount = 6`, slot lock by `SlotUnlocked`, resolve from tree, apply `CooldownAfterChange` to changed slots on the server and in predicted cooldown state), `SpellResolver.cs`/`SpellLoadout.cs`, `PlayerInputReader.cs` + `Input/PlayerControls.inputactions` (add `Cast4`=E, `Cast5`=F, `ToggleTree`=Tab; remove `PickLeft/PickRight`), `ProgressionLedger.cs` (store `SkillTreeState` instead of `PickBook`), match reset path; delete `PickBook.cs` and its tests.
- Test: `Assets/_Project/Tests/EditMode/Progression/SkillTreeServerTests.cs` (plain C# server-side handler extracted as `SkillTreeAuthority`)

**Interfaces:**
- Consumes: Tasks 1–2.
- Produces for Task 5: `PlayerProgression.TreeState : SkillTreeState`, `PlayerProgression.Tree : SkillTreeAsset`, `int UnspentPoints`, `event Action TreeChanged`, `void RequestTake/RequestRelease`; `PlayerCaster.SlotCount == 6`, `bool IsSlotUnlocked(int slot)`, `float CooldownRemaining(int slot)`, `SpellDefinition SpellIn(int slot)`; `PlayerInputReader.ConsumeToggleTreePressed()`, `static bool TreeOpen` (blocks aim/cast, not movement).

- [ ] **Step 1: Write failing tests** for `SkillTreeAuthority.Handle(...)`: wrong-class/out-of-range/no-points requests are ignored; take on a slot with 2 s cooldown left → 5 s; take→release→take within 1 s keeps ≥4 s; `Reset_ClearsTree` returns empty state and level 1.
- [ ] **Step 2: Run tests** — FAIL.
- [ ] **Step 3: Implement**; prediction: cooldown changes from tree edits are server-authoritative and reconciled like existing cooldowns; owner UI may show them optimistically only from SyncVar callbacks.
- [ ] **Step 4: Run tests, regenerate scenes, build Windows** — PASS / "Build Finished, Result: Success".
- [ ] **Step 5: Commit** `feat: network skill tree, six spell slots and change cooldown`

### Task 4: Spell icons — GPT Astra (image generation)

**Files:** Create `Assets/_Project/UI/Icons/Spells/<SpellAssetName>.png` (256×256, transparent, one per spell: 10 existing + 6 new), `Assets/_Project/UI/Icons/Spells/README.md` (prompt style used).
- [ ] **Step 1:** Generate icons in one consistent style matching the dark-violet stone UI and the chunky KayKit look (flat-shaded, bold silhouette, element colour: fire orange-red, frost cyan, lightning yellow, wind mint, water blue).
- [ ] **Step 2:** Check every file is 256×256 RGBA and readable at 48 px; commit `feat: add spell icons`.

### Task 5: New HUD and skill tree screen — Opus + ui-ux-pro-max

**Files:** Modify `UI/Hud.uxml`, `UI/Hud.uss`, `Runtime/UI/HudScreen*.cs`; create `UI/SkillTree.uxml`, `UI/SkillTree.uss`, `Runtime/UI/SkillTreeScreen.cs`; extend `MenuCapture` samples for screenshots.
- Consumes: Task 3 interfaces, Task 4 icons.
- [ ] **Step 1:** Tests: `SkillTreeScreen` view-model (plain C#) shows locked/available/taken/option per node, unspent points, slot lock level labels ("Q — Level 3"); HUD slot view shows lock, cooldown, icon.
- [ ] **Step 2:** Implement HUD: 6 slots with icons, key labels, cooldown sweep, locked state; level + XP; unspent-point badge "Tab: N puan"; health, stocks, players left, kill feed kept.
- [ ] **Step 3:** Implement tree screen (Tab): one column per slot, nodes as two-option cards, click to take, right-click to release, tooltip with the modifier's description, spell-change confirmation shows "5 sn bekleme".
- [ ] **Step 4:** Regenerate, tests, Windows build, screenshots (`Logs/snapshots/hud_*.png`, `tree_*.png`) via `MenuCapture`; commit `feat: new HUD and skill tree screen`.

### Task 6: Whole-branch review and fix wave — code-reviewer (Opus) → owning worker
- [ ] Review `main..HEAD` against spec + this plan; one fix wave; play-test steps for the developer.

## Waves
1. Task 1 (Sol) ‖ Task 4 (Astra images; no Unity needed).
2. Task 2 (Sol).
3. Task 3 (Astra).
4. Task 5 (Opus).
5. Task 6.
Only one Unity process at a time: Unity-running tasks are sequential.
