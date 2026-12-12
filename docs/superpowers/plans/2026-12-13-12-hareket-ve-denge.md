# Plan 12: Smooth movement and control-effect balance

> **For agentic workers:** executed subagent-driven with the routing in `CLAUDE.md`. Workers do not run Unity or git; the conductor builds, tests and commits. Steps use checkbox syntax.

**Goal:** Characters turn, start and stop smoothly, face their aim when casting, and control effects stay in the game without chain-locking anyone.

**Architecture:** Turning and acceleration are pure functions called inside `NetworkPlayerMotor.Simulate`, so they are predicted and reconciled like the rest of movement. Knockback limits live in one plain C# class used on the server by both the player motor and the training dummy. Durations and strengths are data in `SpellAssetBuilder`.

**Tech Stack:** Unity 6.3, C#, Fish-Networking 4.7.4, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-13-12-hareket-enerji-dash-agac-design.md` §3 (approved 2026-12-13).

## Global Constraints

- Predicted state changes only inside `[Replicate]` and is restored in `[Reconcile]`. Damage and knockback are decided on the server.
- Move speed 6 m/s, dodge 5 m / 0.2 s / 1.5 s cooldown, jump heights and `KnockbackDeceleration` 12 do not change in this plan.
- Turn 720°/s; full speed in 0.10 s; stop in 0.08 s; cast facing 0.4 s.
- Knockback never exceeds 13. At or above 8 counts as strong; for 1.5 s afterwards knockback is halved.
- Element, status, spell and zone ids and byte values do not change.
- English code, Turkish player-facing text. No hand edits to `.unity`/`.prefab`.

## Review Focus

1. Two knockbacks landing on one tick, or a weak hit during a strong throw: the strongest wins, speeds never add up. (Task 1)
2. Casting at a target behind the player while running: the projectile leaves toward the aim, not from behind the back. (Task 1)
3. Aim point almost on top of the caster: no NaN and no backwards shot. (Task 1)
4. Turning across the ±180° yaw boundary: takes the short way. (Task 1)
5. A player frozen again right after thawing: refused for 3 s, while damage and reactions still land. (Task 2)

---

### Task 1: Movement and knockback rules (GPT Astra)

**Files** (under `Assets/_Project/`):
- Modify: `Scripts/Runtime/Movement/MovementSettings.cs`, `Movement/MovementMath.cs`, `Player/NetworkPlayerMotor.cs`, `Player/PlayerCaster.cs`, `Feedback/CastVisuals.cs`, `Training/TrainingDummy.cs`
- Create: `Scripts/Runtime/Combat/KnockbackGate.cs`
- Test: `Tests/EditMode/Movement/MovementMathTests.cs`, new `Tests/EditMode/Combat/KnockbackGateTests.cs`

**Interfaces (produces):**
- `MovementSettings`: `TurnDegreesPerSecond = 720f`, `DodgeTurnDegreesPerSecond = 1440f`, `AccelerationSeconds = 0.10f`, `StopSeconds = 0.08f`, `CastFacingSeconds = 0.4f`
- `static float MovementMath.TurnYaw(float current, float target, float degreesPerSecond, float delta)`
- `static Vector3 MovementMath.GroundVelocity(Vector3 current, Vector3 desired, float moveSpeed, float accelerationSeconds, float stopSeconds, float delta)`
- `static Vector3 MovementMath.CastOrigin(Vector3 position, Vector3 forward, Vector3 aim)`
- `sealed class KnockbackGate(float tickDelta)`: `Vector3 Filter(Vector3 impulse, uint tick)`, `static Vector3 Strongest(Vector3 a, Vector3 b)`, `void Reset()`; constants `MaxSpeed = 13f`, `StrongSpeed = 8f`, `ReducedSeconds = 1.5f`, `ReducedMultiplier = 0.5f`

- [ ] **Step 1: Write the failing tests**

`MovementMathTests`:
- `TurnYaw_QuarterSecond_TurnsHalfCircle`: 0 → 179 at 720°/s over 15 steps of 1/60 reaches 179 ± 0.01; after one step it is 12 ± 0.01.
- `TurnYaw_CrossesTheWrapTheShortWay`: 170 → −170, one step of 1/60: `Mathf.DeltaAngle(170, result)` is +12 ± 0.01.
- `GroundVelocity_ReachesFullSpeedInATenthOfASecond`: from zero toward (6,0,0), 6 steps of 1/60 gives magnitude 6 ± 0.01; after 3 steps 3 ± 0.01.
- `GroundVelocity_StopsWithinStopSeconds`: from (6,0,0) toward zero, 5 steps of 1/60 gives exactly zero; after 1 step the speed is > 0.
- `GroundVelocity_NeverExceedsTheFasterOfStartAndGoal`: reversing (6,0,0) → (−6,0,0), every step's magnitude ≤ 6.0001.
- `CastOrigin_FollowsTheAimNotTheFacing`: position zero, forward +Z, aim (0,1,−10) gives (0,1.4,−0.6) ± 0.001.
- `CastOrigin_AimOnTopOfCaster_StaysFiniteAndDoesNotPassTheAim`: aim (0,0,0) gives (0,1.4,0.6) (uses forward); aim (0.2,0,0) gives planar x = 0.1 (half the planar distance, at most 0.6).

`KnockbackGateTests` (tickDelta 1/60):
- `CapsAtThirteen`: 20 → 13, direction kept.
- `AfterAStrongThrow_NextIsHalvedForNinetyTicks`: 13 at tick 100 → 13; 10 at tick 189 → 5; 10 at tick 190 → 10.
- `WeakThrowsDoNotStartTheWindow`: 7.9 at tick 1, then 10 at tick 2 → 10.
- `AHalvedThrowBelowEight_DoesNotExtendTheWindow`.
- `Strongest_KeepsTheLargerAndNeverAdds`: (5,0,0) and (0,0,9) → (0,0,9).
- `Reset_ClearsTheWindow`.

- [ ] **Step 2: Implement the pure functions and `KnockbackGate`.** Tick comparisons use `unchecked` subtraction, as `StatusSet` does. `Filter` zeroes y, then halves if inside the window, then caps; it opens the window when the result is ≥ `StrongSpeed`.

- [ ] **Step 3: Motor.** In `Simulate`:
  - Grounded, unlocked and not dodging: `_horizontalVelocity = GroundVelocity(...)` toward `planar * _slowMultiplier`. Airborne steering stays as it is. A control lock still zeroes horizontal velocity.
  - When a ground dodge ends, `_horizontalVelocity` starts from the dodge heading at `MoveSpeed * _slowMultiplier` (the rule air dodges already use), so the dodge flows into walking or the normal stop.
  - Facing: dodge direction while dodging (at `DodgeTurnDegreesPerSecond`), else cast yaw while cast facing is active, else the input direction; no target keeps the yaw. Always through `TurnYaw`. No turning while control-locked.
  - A dodge that starts sets `_knockbackVelocity` to zero.
  - Cast facing state (yaw and remaining ticks) is predicted state: add it to `ReconcileData`, restore it in `Reconcile`, reset it in `OnStartNetwork`.
  - `ServerApplyKnockback` passes the impulse through the gate, then `_pendingKnockback = Strongest(_pendingKnockback, filtered)`. When consumed: `_knockbackVelocity = Strongest(_knockbackVelocity, _pendingKnockback)`.

- [ ] **Step 4: Caster.** Replace the `CastOrigin` property with `Vector3 CastOriginFor(Vector3 aim)` built on `MovementMath.CastOrigin`, and update all users (ground preview, `Simulate`, `CastVisuals`). An accepted cast calls `NetworkPlayerMotor.BeginCastFacing(float yaw)` from inside the caster's `[Replicate]`, on the owner (including replays) and on the server. Check FishNet's replay and reconcile order for two predicted behaviours on one object and explain in the report why the state stays consistent.

- [ ] **Step 5: Dummy.** `TrainingDummy` uses the same gate and `Strongest`, and resets the gate in `ResetAfterKill`.

- [ ] **Step 6:** Conductor builds and tests; commit `feat: smooth turning, acceleration and cast facing; knockback limits`.

### Task 2: Control-effect numbers (GPT Sol 6.1)

**Files** (under `Assets/_Project/`):
- Modify: `Scripts/Editor/SpellAssetBuilder.cs`, `Tests/EditMode/Elements/ElementCatalogAssetTests.cs`, other EditMode tests that pin the old numbers, `Audio/SPELL_SOUNDS.md` where it quotes them
- Create: `Tests/EditMode/Spells/ControlBalanceAssetTests.cs`

**Interfaces:** consumes nothing from Task 1.

- [ ] **Step 1: Write the failing tests** against the generated assets:
  - `ControlTimes`: Frozen 1.2 s, Stunned 0.8 s, catalog control immunity 3 s.
  - `KnockbackStrengths`: Cyclone 13, Tide 13, Quake 12, FoamRing 10, WindBlast 10, Shatter reaction 11; Blast 9, Meteor 10, Tornado −9 and Undertow −9 unchanged.
  - `EverySpellDealsDamage_AndNothingHeals`: every spell in the catalog has `Damage > 0`; every modifier has `DamageMultiplier > 0`; every status, zone and reaction damage is ≥ 0.
  - `RainCloudAndShallows_DealSixDamage`, and the Shallows zone still deals 0.
  - `Refreeze_IsRefusedForThreeSeconds`: with the catalog's own rules in a `StatusSet` at 1/60, Frozen applied at tick 0 ends at tick 72; applying Frozen at tick 251 fails and at tick 252 succeeds; Burning applied in between succeeds.
- [ ] **Step 2: Change the numbers** in `SpellAssetBuilder` (including `controlImmunitySeconds`, 3f).
- [ ] **Step 3: Update tests that pin old values** to the new ones. Do not loosen any assertion; list each changed assertion in the report.
- [ ] **Step 4:** Conductor builds and tests; commit `feat: balance freezes, stuns and knockback`.

### Task 3: Verify and hand over (conductor)

- [ ] Run the three scene builders, then all EditMode tests; expected `failed=0`.
- [ ] `code-reviewer` on the whole range, with the Review Focus list; fix Critical and Important findings.
- [ ] Windows build, zip, push `plan-12-hareket-ve-denge`.
- [ ] Give the developer a numbered play-test: turning, stopping, casting backwards while running, throw distance, dash out of a throw, refreeze protection.
