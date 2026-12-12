# Spell sounds (Plan 8 power-matched set, Plan 11 Water and Earth rows)

Source: Magic Spell SFX by Leonardo Calvo / The Sound Rack, CC BY 4.0 (see `CREDITS.md`, `Assets/ThirdParty/Audio/MagicSpellSFX/License.txt`).
All files are the 48 kHz `.ogg` versions, unmodified. Paths are relative to `Assets/ThirdParty/Audio/MagicSpellSFX/`.
Abbreviations: `F/` Fire, `I/` Ice, `L/` Lightning, `W/` Wind, `Wa/` Water, `E/` Earth. Prefixes are dropped from names for brevity:
`F/` files start with `fire_spell_`, `I/` with `Ice_Spell_`, `L/` with `lighting_spell_electric_` (sic, the pack's spelling), `W/` with `wind_spell_`, `Wa/` with `water_spell_cast_`, `E/` with `earth_spell_cast_`.

## How tiers were decided

Numbers from `SpellAssetBuilder.cs` (damage, radius, cooldown s, delay s).

| Tier | Rule of thumb | Spells |
|---|---|---|
| Small | Projectile, cooldown 0.6-3 s, damage 10-20 | FireBolt (20, cd 0.6), Spark (10 x3, cd 1), IceLance (12, cd 0.8), IceShards (10 x3, cd 3), Lightning (14, cd 1) |
| Medium | Utility/area, cooldown 3-7 s, radius 3.5-5 | Shatter (10, cd 3, knock 3, +25 vs frozen), Blast (30, r3, cd 4), RainCloud (6, r4, cd 5), WindBlast (6, r3.5, cd 4, knock 10), LavaPool (15, r4, cd 6), Blizzard (10, r5, cd 6), Tornado (6, r4, cd 6, pull), StaticRain (10, r4, cd 7) |
| Ultimate | Kit ultimates, cooldown 25 s, radius 6-7 | Meteor (45, r6, delay 1.2, Fire kit), GlacialAge (20, r7, delay 0.8, Frost kit), Cyclone (25, r6, knock 13, Storm kit), Tide (30, r7, delay 1.2, Water kit), Quake (45, r6, delay 1.2, Earth kit) |

Plan 11 additions to the tiers: Small = WaterBead (12, cd 0.8), Pebble (12, cd 0.6), RubbleVolley (10 x3, cd 3, throttled like Spark/IceShards); Medium = Undertow (pull, cd 7), Shallows (6 initial damage, 0 dmg zone, cd 6), FoamRing (14, cd 5), RockHammer (20, cd 3), FaultStrike (30, r3, cd 6), Collapse (15, r3, cd 4).

Weight was judged with: effective length (time until the signal falls below -40 dB), loud-body length (time within 15 dB of peak), peak RMS, share of energy below 200 Hz and spectral centroid (lower = heavier). Small picks: body 0.2-0.7 s, centroid mostly 1-6 kHz, little sub energy. Medium: body 0.7-2.5 s. Ultimates: body 2-8 s, 60-90 % energy below 200 Hz where the element allows it.

## Spell table

"Variations" = pick one at random per cast (pitch +-5 %). "t=" is when to start the clip, relative to the cast. Delayed spells (Blast, Meteor, ...) play the cast clip at t=0 and the impact at t=delay. Volumes are starting points, relative to the clip at full scale, to be tuned by ear.

| Spell | Tier | Cast clip(s) | Impact / land clip(s) | Optional loop | Vol dB | Note |
|---|---|---|---|---|---|---|
| FireBolt | small | F/fireball_burst_bright_03; var. F/fireball_burst_bright_06 | F/fireball_burst_warm_09; var. F/fireball_burst_warm_07 | none | cast -8, impact -8 | Bright, 0.3-0.5 s body. Frequent, keep <= 3 voices. |
| Spark | small | F/fireball_burst_bright_08; var. F/fireball_burst_bright_05 | F/fireball_burst_bright_07; var. F/fireball_burst_bright_09 | none | cast -10, impact -12 | Lightest fire clips (mean -23 dB). Fires 3 projectiles: play the cast once per volley, impacts at most 1 per 80 ms. |
| IceLance | small | I/cast_and_impact_06; var. I/cast_and_impact_05 | I/fast_impact_08; var. I/fast_impact_07 | none | cast -8, impact -9 | Crystal ping, body 0.2-0.45 s. |
| IceShards | small | I/cast_and_impact_08; var. I/cast_and_impact_07 | I/fast_impact_06; var. I/fast_impact_05 | none | cast -9, impact -11 | Like IceLance but a touch heavier (3 shards, cd 3). Throttle impacts as for Spark. |
| Lightning | small | L/zap_blast_sparkle_bright_03; var. L/zap_blast_sparkle_bright_06 | L/impact_static_light_explode_short_04; var. L/impact_static_light_explode_short_03 | none | cast -7, impact -9 | Shortest zaps (0.25-0.4 s body), no sub. |
| Shatter | medium | I/cast_and_impact_03; var. I/cast_and_impact_04 | I/cast_and_impact_11; var. I/cast_and_impact_12 | none | cast -5, impact -4 | Fuller glassy hit, body ~1 s. The shatter reaction (below) stacks on top when it breaks a frozen target. |
| Blast | medium | F/fireball_burst_warm_03 (t=0, light launch) | F/burst_impact_short_05 (t=0.6); var. F/burst_impact_short_03 | none | cast -8, impact -3 | Low-heavy boom (68 % < 200 Hz), body 0.7 s. Leaves BurningGround: see zone note. |
| RainCloud | medium | Wa/splash_whoosh_04 (t=0) | Wa/thick_splash_01 (t=0.5, cloud opens) | Wa/flowing_loop_02 (bright water hiss, 18.7 s, cut at zone end) | cast -7, land -6, loop -16 | Pack has no rain loop; flowing_loop_02 is the closest (bright, c=4.8 kHz). Check that the loop point is seamless. |
| WindBlast | medium | W/cast_air_short_whoosh_01; var. W/cast_air_short_rise_whoosh_02 | W/cast_air_impact_splash_01 (t=0.2) | none | cast -6, impact -5 | Air burst with push; 1-2 s total. |
| LavaPool | medium | F/burst_evolving_warm_04 (t=0) | F/burst_impact_short_04 (t=0.8) | F/long_soft_02 (rumbling bed, quiet, 9.75 s) | cast -7, land -5, loop -14 | soft_02 is the quietest/rumbliest fire bed (peak RMS -13 dB, 64 % bass): reads as bubbling lava. Fade loop in/out. |
| Blizzard | medium | I/whoosh_belly_02; var. I/whoosh_belly_03 | I/charge_impact_08 (t=0.0, it peaks ~1 s in = delay 0.8) | W/frost_air_long_02 (icy wind, 6 s) | cast -9, land -6, loop -12 | Light cast, crystalline landing, wind bed for the lingering chill. |
| Tornado | medium | W/cast_air_rise_thump_02 (t=0) | W/cast_air_impact_splash_03 (t=0.6) | W/cast_air_long_loop_01 (16 s wind bed) | cast -6, land -4, loop -14 | rise_thump builds toward the delay. Loop should fade out with the pull. |
| StaticRain | medium | L/zap_blast_sparkle_bright_08 (t=0) | L/impact_thunder_static_warm_02 (t=1.0) | L/loop_static_sparkle_bright_02 (5 s) | cast -7, land -6, loop -14 | Crackling bed under the 4 s storm. |
| Meteor | ultimate | F/fireball_burst_dark_01 (t=0, heavy whoosh) + E/meteor_explosion_04 (t=0, incoming rumble whose explosion lands ~1.2-3 s in) | F/burst_impact_short_01 (t=1.2, sharp transient on top of the earth blast) | none | cast -2, explosion 0, crack -2 | Heaviest clips in the pack (explosion_04: 15.6 s, 90 % below 200 Hz, body 7.5 s). Rocky timbre adds weight to the fire spell. If the boom lands late/early, shift E/meteor_explosion_04's start; it has a quiet lead-in up to ~1 s. |
| GlacialAge | ultimate | I/cast_and_impact_10 (t=0, heaviest ice hit: 69 % bass, peak at 0.85 s = delay 0.8) | I/cast_special_power_01 (t=0, 9 s freezing swell, layer) | none | main -1, layer -5 | special_power_01 peaks ~4.7 s in; use as a long tail/bed. Alternative if too slow: skip it. |
| Cyclone | ultimate | W/cast_air_rise_loud_impact_01 (t=0, loudest wind clip, body 2.8 s) | L/impact_thunder_loud_dark_02 (t=0.5, 2.65 s bass thunder, 68 % < 200 Hz) | none | cast -2, thunder -3 | Thunder supplies the low end the wind pack lacks. |
| WaterBead | small | Wa/fast_ball_power_01; var. Wa/fast_ball_power_02 | Wa/impact_ball_01; var. Wa/impact_ball_03 | none | cast -9, impact -10 | Light watery pop, 1.4 s impact tail is mostly silence. |
| Undertow | medium | Wa/drown_bubble_01 (t=0) | Wa/bubble_power_03 (t=0.45, pull starts) | none | cast -7, impact -6 | Bubbly "being drawn down" character. |
| Shallows | medium | Wa/soft_drop_02 (t=0) | Wa/rise_smooth_impact_01 (t=0.5) | Wa/flowing_loop_02 (shared with RainCloud, 18.7 s) | cast -8, land -7, loop -18 | Calm and quiet on purpose: the zone does no damage. |
| FoamRing | medium | Wa/splash_whoosh_03 (t=0) | Wa/rise_impact_splash_01 (t=0.9, the outward push) | none | cast -7, impact -5 | Whoosh into a wide splash. |
| Tide | ultimate | Wa/slow_ball_power_03 (t=0) + Wa/bubble_power_05 at -4 dB (layer) | Wa/rise_impact_wave_02 (t=1.2, 8.6 s wave) | none | cast -2, layer -4, impact -1 | Longest water clip in the pack; water has little sub energy, so the wave is the weight. |
| Pebble | small | E/magic_whoosh_01 | E/stone_dry_impact_01; var. E/stone_dry_impact_02 | none | cast -10, impact -9 | Short dry stone tick. |
| RockHammer | medium | E/magic_whoosh_02 | E/impact_ground_rock_debris_02 | none | cast -7, impact -4 | Heavier debris impact for the shattering hit. |
| FaultStrike | medium | E/rise_ground_02 (t=0, builds toward the 0.8 s delay) | E/impact_ground_rock_debris_01 (t=0.8) | none | cast -6, impact -3 | Ground rise then debris. |
| RubbleVolley | small | E/morph_rocks_02 | E/stone_dry_impact_03 | none | cast -9, impact -11 | Three pellets per cast: impacts throttled to 2 voices. |
| Collapse | medium | E/rise_rocks_03 (t=0) | E/falling_rocks_02 (t=0.2) | none | cast -7, impact -5 | Short warning (delay 0.2): falling rocks right after the cast. |
| Quake | ultimate | E/rise_ground_03 (t=0) + E/morph_rocks_04 at -4 dB (layer) | E/earthquake_power_03 (t=1.2, 12.2 s rumble) | none | cast -2, layer -4, impact -1 | Heaviest Earth clip chosen for the delay 1.2 ultimate. |

Rejected on purpose: `earthquake_power_01/02/04` (22-32 s; `earthquake_power_03`, 12 s, is the Quake impact), `Ice_Spell_long_loop_*` and `*_long_freeze_loop_*` (14-28 s), quiet-lead-in clips (`rise_thump_*`, `meteor_explosion_01-03`) for anything with no matching delay.

## Reactions

| Reaction (id) | Existing SoundEvent | Main clip(s) | Layer / variation | Vol dB | Note |
|---|---|---|---|---|---|
| Steam (5) | Steam | Wa/splash_whoosh_01 | F/fireball_burst_bright_02 at -8 dB (hot flash) | -4 | Area 3 m, 15 dmg: medium weight. |
| Melt (2) | (none; reuse Steam at -6 dB or add `Melt`) | Wa/thick_splash_02 | Wa/drown_drop_02 at -6 dB, delay 0.1 s | -6 | Light wet splash. |
| Freeze (3) | Freeze | I/charge_impact_09; var. I/charge_impact_10 | none | -5 | Crystalline lock (low sub, bright centroid ~5 kHz). |
| Shatter (1) | IceShatter | I/cast_and_impact_02; var. I/cast_and_impact_01 | I/fast_impact_02 at -4 dB (hard crack) | -3 | 25 bonus dmg + knockback 14: noticeably heavier than IceLance. |
| Electrocute (4) | Shock / ElectricZap | L/zap_blast_sparkle_dark_05; var. L/zap_blast_sparkle_dark_08 | L/impact_static_light_explode_02 at -6 dB | -4 | Dark zaps have the most low end (83 % < 200 Hz). |
| Firestorm (6) | FlameStorm | F/charge_explosion_wet_02 | F/long_hard_01 as a 4.5 s bed at -8 dB (fade out with the zone) | -3 | Zone x1.5 radius: large. |

## Files not mapped to a spell

None: every copied file above is used (97 files). Anything else from the pack stays outside the project.
