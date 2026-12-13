# Plan 15: Branching skill tree and HUD size

> **For agentic workers:** executed subagent-driven with the routing in `CLAUDE.md`. Workers do not run Unity or git; the conductor builds, tests and commits. Steps use checkbox syntax.

**Goal:** Every class gets a 48-node branching tree that changes damage, energy, movement and dash, and the player can shrink the HUD in the settings.

**Architecture:** One shared graph (`SkillTreeTopology`) and one content asset per class. Plain C# rules decide everything from two 64-bit fields; `TreeBonuses` turns a state into capped numbers. The server owns the state. Predicted values (energy limits, move speed, dash) travel in the existing reconcile data.

**Tech Stack:** Unity 6.3, C#, Fish-Networking 4.7.4 (30 ticks per second), UI Toolkit, NUnit EditMode tests.

**Spec:** `docs/superpowers/specs/2026-12-13-12-hareket-enerji-dash-agac-design.md` §6 (approved 2026-12-13). HUD size: developer request of 2026-12-13.

## Global Constraints

- 48 nodes per class: 3 branches × (10 small, 4 notable, 2 keystone). Same graph for all classes, different content.
- A node can be taken when it touches the centre or a taken node. Releasing is refused when a remaining node would lose its connection to the centre.
- 19 points at level 20. A keystone costs at least 7 points; at most 2 keystones.
- Q/E/F spells are chosen without points; slots open at level 3, 7, 12; without a choice the first candidate is used.
- Caps from the tree: damage +25 %, health +40, cooldown −20 %, maximum energy +40. Also `[Claude]`: energy regeneration ±30 %, move speed ±10 %, dash cooldown −25 %, knockback dealt ±30 %, knockback taken −30 %, reaction damage +30 %, one extra dash charge. Damage and cooldown caps include the upgrades of that one spell, per projectile.
- No node restores health. Raising the maximum by a tree edit never raises current health or energy; lowering it clamps them. (Today `Health.SetMax` adds the difference; that stays for level-ups only.)
- Spells named by a changed notable, keystone or spell choice keep the 5 s lock. Pure global bonuses lock nothing, otherwise every +2 % would silence the whole bar. `[Claude]`
- The server validates every change. Predicted state changes only inside `[Replicate]` and is restored in `[Reconcile]`. English code, Turkish player text. No hand edits to `.unity`/`.prefab`.

## Review Focus

1. Taking and releasing a health or energy node again and again: no healing, no free energy. (Task 2)
2. Editing the tree during a dash or with a spent charge: no free charge, no rubber-banding, same result on replay. (Task 2)
3. Choosing a spell that another slot already holds: both slots end with different, valid spells, also when the other slot is still locked. (Task 1)
4. Invalid ids from a modified client (node ≥ 48, option ≥ 2, locked slot, third keystone): refused, state unchanged. (Tasks 1 and 2)
5. Dying, respawning, reconnect-free rematch: bonuses survive death, vanish with `Reset()`. (Task 2)

## The graph

Ids are `branch * 16 + local`. Local nodes (polar position: radius 0..1, angle relative to the branch axis; axes at 90°, 210°, 330°, y up):

| Local | Kind | Linked to | Radius, angle |
|---|---|---|---|
| 0 | small | centre, 1 | 0.16, 0° |
| 1 | small | 0, 2 | 0.30, 0° |
| 2 | small | 1, 3, 7 | 0.44, 0° |
| 3 | small | 2, 4, 11 | 0.56, −20° |
| 4 | notable | 3, 5, 15 | 0.70, −16° |
| 5 | small | 4, 6 | 0.84, −14° |
| 6 | keystone | 5 | 1.00, −13° |
| 7 | small | 2, 8, 13 | 0.56, 20° |
| 8 | notable | 7, 9, 15 | 0.70, 16° |
| 9 | small | 8, 10 | 0.84, 14° |
| 10 | keystone | 9 | 1.00, 13° |
| 11 | small | 3, 12 | 0.66, −38° |
| 12 | notable | 11, bridge | 0.80, −46° |
| 13 | small | 7, 14 | 0.66, 38° |
| 14 | notable | 13, bridge | 0.80, 46° |
| 15 | small | 4, 8 | 0.72, 0° |

Bridges: 14 of branch b ↔ 12 of branch b+1 (wrapping).

## Content

Global codes, in percent or points: `D` damage, `H` health, `E` maximum energy, `R` energy regeneration, `C` cooldown reduction (negative = longer), `M` move speed, `S` dash cooldown reduction, `X` extra dash charge, `K` knockback dealt, `T` knockback taken reduction, `Z` reaction damage.
Spell codes (multipliers on one slot): `d` damage, `c` cooldown, `v` speed, `r` radius, `g` range, `t` delay, `k` knockback, `nA/B` A projectiles B° apart.

**Small nodes** (local 0,1,2,3,5,7,9,11,13,15):

| Branch | Values | Class changes |
|---|---|---|
| 0 Yıkım | D2 H4 D2 D2 D2 C2 C2 D2 H4 D2 | Ateş: 7→D2. Su: 1,13→E5. Buz: 9→K3 |
| 1 Akış | R3 E5 M1 E5 R3 S3 M1 R3 S3 E5 | Toprak: 2,9→H4 |
| 2 Element | Z3 H4 T3 Z3 H4 K3 K3 C2 T3 Z3 | Fırtına: 1,5→M1 |

**Notables (4, 8, 12, 14) and keystones (6, 10).** "Sol"/"Sağ"/"Q"/"E"/"F"/"R" is the slot.

| Class, branch | 4 | 8 | 12 | 14 | Keystone 6 | Keystone 10 |
|---|---|---|---|---|---|---|
| Ateş, Kor | Yoğun Kor: Sol d1.12 | Sarsıcı Patlama: Sağ k1.3 | Geniş Patlama: Sağ r1.2 | Ağır Meteor: R d1.15 | İkiz Ateş: Sol n2/6 d0.65 | Cam Top: D12 H−20 |
| Ateş, Alev Akışı | Hızlı Ateş: Sol v1.25 g1.1 | Kısa Fitil: Sağ c0.85 | Q Ustalığı: Q c0.85 | Erken Meteor: R t0.8 | Sönmeyen Alev: R20 D−6 | Kaçan Alev: S20 H−15 |
| Ateş, Tutuşma | Geniş Etki: E r1.15 | Güçlü Etki: F d1.12 | İri Ateş: Sol r1.5 v0.9 | Geniş Meteor: R r1.15 | Zincirleme Tutuşma: Z20 C−8 | Saf Alev: Sol d1.2, uygulamaz Yanıyor |
| Buz, Kırılma | Keskin Mızrak: Sol d1.12 | Ağır Parça: Sağ d1.2 c1.1 | Uzak Mızrak: Sol g1.2 v1.15 | Kırıcı Çağ: R d1.2 | Çift Mızrak: Sol n2/6 d0.65 | Kırılgan Güç: D12 H−20 |
| Buz, Buzul Akışı | Seri Mızrak: Sol c0.88 | Seri Parça: Sağ c0.85 | Q Ustalığı: Q c0.85 | Erken Çağ: R t0.85 | Dingin Zihin: E30 M−4 | Kaygan Buz: S20 H−15 |
| Buz, Ayaz | Geniş Etki: E r1.15 | Güçlü Etki: F d1.12 | Parça Yağmuru: Sağ n3/14 d0.45 | Kalın Mızrak: Sol r1.5 v0.9 | Derin Ayaz: Z20 C−8 | Islak Mızrak: Sol d0.9, Su elementi ve Islak |
| Fırtına, Gök Gürültüsü | Ağır Şimşek: Sol d1.15 c1.05 | Kesici Rüzgâr: Sağ d1.25 | Uzun Şimşek: Sol g1.2 | Yıkıcı Kasırga: R d1.2 | Çatallı Şimşek: Sol n3/12 d0.45 | Fırtına Yüreği: D12 H−20 |
| Fırtına, Esinti | Seri Şimşek: Sol c0.88 | Seri Rüzgâr: Sağ c0.85 | Q Ustalığı: Q c0.85 | Ani Kasırga: R t0.8 | Statik Depo: R20 D−6 | Rüzgâr Adımı: M8 H−20 |
| Fırtına, Yük | Geniş Etki: E r1.15 | Güçlü Etki: F d1.12 | Geniş Rüzgâr: Sağ r1.2 | Kalın Şimşek: Sol r1.6 | Aşırı Yük: Z20 C−8 | Sert Rüzgâr: K20 D−6 |
| Su, Dalga | Sert Boncuk: Sol d1.12 | Ezici Akıntı: Sağ d1.25 | Uzak Boncuk: Sol g1.2 v1.15 | Ağır Gelgit: R d1.2 | Çift Boncuk: Sol n2/6 d0.65 | Girdap Yüreği: D12 H−20 |
| Su, Akıntı | Seri Boncuk: Sol c0.88 | Seri Akıntı: Sağ c0.85 | Q Ustalığı: Q c0.85 | Erken Gelgit: R t0.85 | Üçüncü Dalga: X1 H−20 | Derin Kaynak: E30 M−4 |
| Su, Derinlik | Geniş Etki: E r1.15 | Güçlü Etki: F d1.12 | Geniş Akıntı: Sağ r1.15 | Geniş Gelgit: R r1.1 | Akışkan Kombo: Z20 C−8 | Buzlu Boncuk: Sol d0.9, Buz elementi ve Üşümüş |
| Toprak, Taş | Sivri Çakıl: Sol d1.12 | Ağır Çekiç: Sağ d1.2 c1.1 | Uzak Çekiç: Sağ g1.2 v1.2 | Ağır Sarsıntı: R d1.15 | Çakıl Yağmuru: Sol n3/10 d0.45 | Ezici Güç: D12 K−30 |
| Toprak, Toprak Nefesi | Seri Çakıl: Sol c0.88 | Seri Çekiç: Sağ c0.85 | Q Ustalığı: Q c0.85 | Erken Sarsıntı: R t0.85 | Sabır: R20 D−6 | Kayan Zemin: S20 E−20 |
| Toprak, Dayanak | Geniş Etki: E r1.15 | Güçlü Etki: F d1.12 | İri Çekiç: Sağ r1.4 | Geniş Sarsıntı: R r1.1 | Zincir Çöküş: Z20 C−8 | Kaya Duruşu: T30 H15 M−6 |

## Shared interface (all tasks code against exactly this)

Namespace `BuyucuArena.Progression` unless noted.

- `enum TreeNodeKind : byte { Small, Notable, Keystone }`
- `struct SkillTreeState { ulong Taken; ulong OptionBits; }`: `Taken` bits 0..47; `OptionBits` bit `slot - 2` set = second candidate of Q/E/F.
- `static class SkillTreeTopology`: `const int NodeCount = 48, BranchCount = 3, NodesPerBranch = 16`; `const int MaxKeystones = 2`; `TreeNodeKind KindOf(byte id)`; `bool IsRoot(byte id)`; `ulong NeighboursOf(byte id)`; `IReadOnlyList<TreeEdge> Edges` (`readonly struct TreeEdge { byte A, B }`, without the centre links); `Vector2 PositionOf(byte id)`.
- `static class SkillTreeRules`: `PointsAt(int level)`, `SpentPoints(state)`, `UnspentPoints(state, level)`, `SlotUnlocked(slot, level)`, `CooldownAfterChange` as today; `int Keystones(SkillTreeState)`; `bool CanTake(SkillTreeState, byte node, int level)`; `bool TryTake(ref SkillTreeState, byte node, int level)`; `bool CanRelease(SkillTreeState, byte node)`; `bool TryRelease(ref SkillTreeState, byte node)`; `ulong PathTo(ulong taken, byte node)` = the fewest missing nodes including the target, deterministic, 0 when already taken or invalid.
- `readonly struct TreeBonuses`: `float Damage, EnergyRegen, Cooldown, MoveSpeed, DashCooldown, Knockback, KnockbackTaken, ReactionDamage` (multipliers, 1 = none), `int MaxHealth, MaxEnergy, DashCharges` (added); `static readonly TreeBonuses None`. Already capped.
- `BuyucuArena.Spells.SkillTreeAsset`: `byte SpellFor(int slot, SkillTreeState)` (slots 0..4, never 0); `byte[] Candidates(int slot)`; `bool TryChooseSpell(ref SkillTreeState, int slot, byte option)`; `TreeBonuses BonusesFor(SkillTreeState)`; `IReadOnlyList<SpellModifier> ModifiersFor(int slot, SkillTreeState)` (slots 0..5, no allocation after the first call for the same taken nodes is not required); `string NameOf(byte node)`; `string DescribeEffect(byte node)`; `string DescribeCost(byte node)` (empty when it has none); `int SlotOf(byte node)` (−1 for global nodes); `string BranchName(int branch)`; `int ChangedSlots(SkillTreeState before, SkillTreeState after)`.
- `enum TreeAction : byte { Take, Release, ChooseSpell }`; `static bool SkillTreeAuthority.Handle(SkillTreeAsset tree, int level, ref SkillTreeState state, SkillCooldownState cooldowns, TreeAction action, byte target, byte option)`: `target` is the node, or the slot for `ChooseSpell`.
- `BuyucuArena.Spells.SpellResolver.Resolve(SpellDefinition spell, IReadOnlyList<SpellModifier> modifiers, float cooldownMultiplier, float projectileSpeedMultiplier, TreeBonuses bonuses)`; the old overload forwards `TreeBonuses.None`.
- `BuyucuArena.Player.PlayerProgression`: `RequestTake(byte node)`, `RequestRelease(byte node)`, `RequestSpell(byte slot, byte option)`, `TreeBonuses Bonuses`, `int MaxHealth`; `TreeChanged`, `TreeState`, `Tree`, `UnspentPoints` stay.
- `BuyucuArena.UI.GameSettings.HudScale` (0.6..1.2, default 1).

---

### Task 1: Rules, content and spell numbers (GPT Sol 6.1)

**Files:** `Runtime/Progression/SkillTreeTopology.cs`, `TreeBonuses.cs` (new), `SkillTreeRules.cs`, `SkillTreeAuthority.cs`, `SkillTreeState.cs`; `Runtime/Spells/SkillTreeAsset.cs`, `SpellResolver.cs`; `Editor/SkillTreeBuilder.cs`, new `Editor/SkillTreeContent.cs`, `Editor/SpellAssetBuilder.cs` only where the old tree modifiers are made; tests under `Tests/EditMode/Progression` and `Tests/EditMode/Spells`.

- [ ] Tests first, with these facts: 48 nodes, 30/12/6 kinds; every node reachable; every keystone path from an empty tree costs exactly 7; edges symmetric; no two nodes closer than 0.12; bridges exist. Take needs a link and a point; third keystone refused; ids 48..255 refused. Release of a middle node refused, of a leaf allowed, of a node in the 4-15-8 loop allowed when the rest stays linked. `PathTo` from empty to local 6 has 7 nodes; each greedy step along it is takeable.
- [ ] Spell choice: defaults are the first candidates and all different in all five trees; choosing a spell that another slot holds moves that slot to its other candidate, and so on until all five spells differ; tested for every class, slot and option from every reachable state.
- [ ] Content: all five assets against the tables above (names, values, branch names); each notable names its spell in Turkish; a cost is separate text. Caps: all 48 nodes together never exceed the caps, per spell as well; 2000 random legal trees keep damage ≤ 1.25 and cooldown ≥ 0.8 per spell, and no description mentions healing.
- [ ] Authority: changed slots get the 5 s lock, global nodes lock nothing, a refused request changes neither state nor cooldowns.
- [ ] Delete `SkillNode`, `SkillTreeLayout` and unused old tree modifiers.

### Task 2: Server and prediction (GPT Astra)

**Files:** `Runtime/Player/PlayerProgression.cs`, `PlayerCaster.cs`, `PlayerCombat.cs`, `NetworkPlayerMotor.cs`, `PlayerDash.cs`; `Runtime/Networking/PlayerSpawner.cs`; `Runtime/Combat/Health.cs`; `Runtime/Spells/EnergyState.cs`; `Runtime/Movement/DashState.cs`, `DashDefinition.cs`; their tests.

- [ ] RPCs as in the interface; same owner, class and match checks as today.
- [ ] Health: level-ups keep adding the difference, tree edits do not; spawn uses the full total. Test: 100 take/release rounds on a wounded player leave health unchanged.
- [ ] Energy: maximum and regeneration come from the bonuses, predicted from the reconciled tree; an edit never adds energy.
- [ ] Move speed, dash cooldown and dash charges: compact values in the motor's state, changed by the server inside a tick and restored in `[Reconcile]`; the server's own dash clock uses the same values. Frozen slow, knockback and dash distance keep working. Test an edit with spent charges and during a dash.
- [ ] Damage, cooldown, knockback dealt through `SpellResolver`; slot 5 takes modifiers too. Reaction damage by the attacker's bonus, knockback taken by the victim's, before `KnockbackGate`.

### Task 3: HUD size (Sonnet 5.5)

**Files:** `Runtime/UI/GameSettings.cs`, `SettingsPanel.cs`, `UI/SettingsPanel.uxml`, `Common.uss` if needed, `HudScreen.cs`, new `HudScaleRules.cs`, `MenuCapture.cs`, tests.

- [ ] Setting "HUD boyutu", %60 to %120 in steps of 5, default %100, with the percentage beside the slider; saved like the other settings, clamped when read.
- [ ] It scales the match box (from the top left, where it is anchored), kill feed (top right), key hints (their own corner) and the bottom block (bottom centre). Centre messages, scoreboard, crosshair and menus keep their size. The change is visible at once behind the ESC menu.
- [ ] Capture pictures at %60, %100 and %120.

### Task 4: Tree screen (Sonnet 5.5; after Task 3)

**Files:** `Runtime/UI/SkillTreeScreen.cs`, `SkillTreeView.cs`, `SkillTreeViewModel.cs`, new `TreeCanvasMath.cs`, `UI/SkillTree.uxml`/`.uss`, `MenuCapture.cs`, `HudSlotViewModel` texts if they mention choosing a spell, tests.

- [ ] K opens the full-screen tree; the whole tree fits at 1280×720 and 1920×1080. Drag pans, the wheel zooms towards the cursor, both bounded. The game keeps running behind it.
- [ ] Small = small circle, notable = larger ring with the spell's icon, keystone = octagon or diamond. Taken, takeable, closed differ in colour and in form (fill, ring, lock). Taken links glow. Branch names stand at the branches.
- [ ] Side card (the centre of the graph has no room): three spell choices Q, E, F with both candidates, the level that opens a locked one, and a note when a choice moves another slot's spell.
- [ ] Hover: name, effect, cost, what a click does. On a distant node the shortest path lights up with "N puan". Left click takes, right click releases; a refused release says why. A drag is never a click.
- [ ] Points, level, keystones "0/2", current totals of the bonuses.
- [ ] No per-frame allocations; repaint only on change. Sounds as today.

### Task 5: Verify and hand over (conductor)

- [ ] Builders, all EditMode tests (`failed=0`), pictures, `code-reviewer`, fixes, Windows build, zip, push `plan-15-dallanan-agac`, numbered play-test.
