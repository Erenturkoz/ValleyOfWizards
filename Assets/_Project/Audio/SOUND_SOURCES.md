# Sound sources (Plan 8)

Event names below are the exact keys Task 2's builder maps. Paths are relative to `Assets/`.
Abbreviations: `G/` = `_Project/Audio/Generated/` (synthesized by `tools/synth_sfx.py`, no credit needed);
`K/Rpg/` = `ThirdParty/Audio/Kenney/RPGAudio/`; `K/Imp/` = `.../ImpactSounds/`; `K/Int/` = `.../InterfaceSounds/`; `K/Sci/` = `.../SciFiSounds/`; `Music/` = `ThirdParty/Audio/Music/`.
"Variations" = the builder plays one at random (pitch +-5-8 %). "Layer" = played together with the main clip(s).
All Kenney files are .ogg, CC0.

| Event | Project path(s) | Source | Layering intent |
|---|---|---|---|
| cast fire | G/fire_cast.wav; K/Sci/laserLarge_000.ogg | synthesized + Kenney sci-fi | Main = fire_cast; layer laserLarge_000 at -8 dB for a punchy launch. |
| cast frost | G/frost_shimmer.wav; K/Int/glass_004.ogg | synthesized + Kenney interface | Main = frost_shimmer; layer glass_004 at -6 dB (glassy ping). |
| cast lightning | G/lightning_crackle.wav; K/Sci/laserRetro_000.ogg | synthesized + Kenney sci-fi | Main = laserRetro_000 (sharp zap); layer lightning_crackle at -4 dB. |
| cast wind | G/wind_gust.wav; K/Rpg/cloth1.ogg | synthesized + Kenney RPG | Main = wind_gust; layer cloth1 at -8 dB for swish transient. |
| cast water | G/water_splash.wav; K/Sci/slime_000.ogg | synthesized + Kenney sci-fi | Main = water_splash; layer slime_000 at -8 dB (wet bubble). |
| cast generic | K/Sci/laserSmall_000.ogg; K/Sci/forceField_000.ogg | Kenney sci-fi | Variations (laserSmall_000 main; forceField_000 as shimmer layer at -8 dB if wanted). |
| impact small | K/Imp/impactSoft_medium_000.ogg; K/Imp/impactSoft_medium_001.ogg; K/Imp/impactGeneric_light_000.ogg | Kenney impact | Variations of one short thud; frequent, keep voices <= 3. |
| explosion big | K/Sci/explosionCrunch_004.ogg; K/Sci/explosionCrunch_003.ogg; K/Sci/lowFrequency_explosion_000.ogg; K/Imp/impactBell_heavy_000.ogg | Kenney sci-fi + impact | Main = explosionCrunch_004 (variation: _003); layer lowFrequency_explosion_000 at -4 dB for sub; impactBell_heavy_000 at -14 dB as tail. |
| ice shatter | K/Imp/impactGlass_heavy_001.ogg; K/Imp/impactGlass_medium_000.ogg; K/Int/glass_004.ogg | Kenney impact + interface | Variations of glass break; glass_004 layer at -8 dB. |
| electric zap | K/Sci/laserRetro_002.ogg; K/Sci/laserSmall_004.ogg; K/Int/glitch_001.ogg; G/lightning_crackle.wav | Kenney + synthesized | Main = laserRetro_002 (variation: laserSmall_004); glitch_001 + lightning_crackle layered at -8 dB. |
| steam | G/steam_hiss.wav; K/Sci/forceField_002.ogg | synthesized + Kenney sci-fi | Reaction. Main = steam_hiss; forceField_002 layer at -10 dB. |
| freeze | G/frost_shimmer.wav; K/Int/glass_003.ogg; K/Imp/impactGlass_light_001.ogg | synthesized + Kenney | Reaction. glass_003 / impactGlass_light_001 as crack transient, frost_shimmer layered at -4 dB. |
| shock | G/lightning_crackle.wav; K/Int/glitch_002.ogg; K/Sci/laserRetro_004.ogg | synthesized + Kenney | Reaction. Main = laserRetro_004; glitch_002 stutter at -6 dB; lightning_crackle at -6 dB. |
| flame storm | G/fire_cast.wav; G/fire_crackle_loop.wav; K/Sci/explosionCrunch_000.ogg | synthesized + Kenney sci-fi | Reaction. One-shot: fire_cast + explosionCrunch_000 at -8 dB. fire_crackle_loop (seamless, 4 s) is an optional looping bed for a lingering storm/torch. |
| player hurt | K/Imp/impactPunch_medium_001.ogg; K/Imp/impactPunch_heavy_002.ogg; K/Imp/impactSoft_heavy_000.ogg | Kenney impact | Variations (no voice grunts exist); soft_heavy as low layer at -6 dB if wanted. |
| player death | K/Imp/impactPunch_heavy_000.ogg; K/Sci/explosionCrunch_000.ogg; K/Rpg/dropLeather.ogg | Kenney impact + sci-fi + RPG | Main = impactPunch_heavy_000; explosionCrunch_000 at -10 dB; dropLeather at -4 dB 0.15 s later (collapse). |
| jump | K/Rpg/cloth4.ogg; K/Rpg/cloth2.ogg; K/Rpg/handleSmallLeather.ogg | Kenney RPG | Variations; short cloth swish, low volume. |
| land | K/Imp/footstep_concrete_001.ogg; K/Imp/footstep_concrete_002.ogg; K/Rpg/footstep03.ogg | Kenney impact + RPG | Variations (dungeon stone floor = concrete first). |
| dodge | MagicSpellSFX/Wind/wind_spell_cast_air_transient_whoosh_02/06/08.ogg | Magic Spell SFX (CC BY 4.0) | Quick air whoosh variations (2026-12-11, developer asked for a different dodge sound). |
| dash fire | MagicSpellSFX/Fire/fire_spell_fireball_burst_bright_05/08.ogg; Wind/wind_spell_cast_air_transient_whoosh_06.ogg | Magic Spell SFX (CC BY 4.0) | Plan 14: burst plus a short air whoosh. |
| dash frost | MagicSpellSFX/Ice/Ice_Spell_whoosh_belly_02/03.ogg; Ice/Ice_Spell_fast_impact_05.ogg | Magic Spell SFX (CC BY 4.0) | Plan 14: low icy whoosh plus a quiet ice tick. |
| dash storm | MagicSpellSFX/Lightning/lighting_spell_electric_zap_blast_sparkle_bright_06/08.ogg; ..._impact_static_light_explode_short_03.ogg | Magic Spell SFX (CC BY 4.0) | Plan 14: zap at the start, a crack 60 ms later for the arrival. |
| dash water | MagicSpellSFX/Water/water_spell_cast_splash_whoosh_03.ogg; ..._soft_drop_02.ogg | Magic Spell SFX (CC BY 4.0) | Plan 14: splash whoosh plus a drop. |
| dash earth | MagicSpellSFX/Earth/earth_spell_cast_magic_whoosh_01.ogg; ..._morph_rocks_02.ogg | Magic Spell SFX (CC BY 4.0) | Plan 14: heavy whoosh plus grinding rock. |
| dash slam | MagicSpellSFX/Earth/earth_spell_cast_impact_ground_rock_debris_01.ogg; ..._stone_dry_impact_03.ogg; K/Imp/impactSoft_heavy_000.ogg | Magic Spell SFX (CC BY 4.0) + Kenney impact (CC0) | Plan 14: landing slam of the Earth dash, 3D for everyone. |
| level up | K/Int/confirmation_002.ogg; K/Int/confirmation_004.ogg; K/Int/maximize_005.ogg | Kenney interface | Main = confirmation_002 (variation _004); maximize_005 layer at -6 dB for rising feel. |
| skill take | K/Int/confirmation_001.ogg; K/Int/select_003.ogg; K/Int/pluck_001.ogg | Kenney interface | Main = confirmation_001; pluck_001 layer at -6 dB. |
| skill release | K/Int/minimize_004.ogg; K/Int/drop_002.ogg; K/Int/switch_003.ogg | Kenney interface | Reverse feel of take: minimize_004 main, drop_002 layer at -6 dB. |
| skill locked | K/Int/error_003.ogg; K/Int/error_001.ogg; K/Int/error_005.ogg | Kenney interface | Denied buzz; error_001 for short repeat, error_003 default. |
| countdown beep | K/Int/tick_004.ogg; K/Int/select_001.ogg | Kenney interface | Per-second beep (tick_004 main). Final "go" uses match start. |
| match start | K/Rpg/metalLatch.ogg; K/Imp/impactBell_heavy_004.ogg; K/Int/bong_001.ogg; K/Int/open_001.ogg | Kenney RPG + impact + interface | metalLatch + impactBell_heavy_004 together; bong_001 at -4 dB as the "go" punctuation; open_001 optional. |
| victory | G/victory_chime.wav; K/Int/confirmation_003.ogg; K/Imp/impactBell_heavy_000.ogg; K/Rpg/handleCoins.ogg | synthesized + Kenney | Main = victory_chime; confirmation_003 at -8 dB; impactBell_heavy_000 at -12 dB; handleCoins at -8 dB 0.3 s later. |
| ui hover | K/Int/tick_001.ogg; K/Int/select_001.ogg; K/Int/click_002.ogg | Kenney interface | Ultra-short tick (tick_001 main), very quiet. |
| ui click | K/Int/click_001.ogg; K/Int/select_002.ogg; K/Int/toggle_001.ogg | Kenney interface | Clean click; click_001 main. |
| ui back | K/Int/back_001.ogg; K/Int/back_002.ogg; K/Int/close_001.ogg | Kenney interface | back_001 main (variation back_002). |
| menu music | Music/The_Old_Tower_Inn.mp3 | OpenGameArt, CC0 | Loop (105.48 s), ~1 s fade between scenes/phases. |
| health potion | K/Int/glass_004.ogg; MagicSpellSFX Water drown_bubble_01 | Kenney interface + Magic Spell SFX | Plan 13. Glass clink with a soft bubble layer at -8 dB. Positional. |
| energy potion | K/Int/glass_003.ogg; MagicSpellSFX Lightning zap_blast_sparkle_bright_03 | Kenney interface + Magic Spell SFX | Plan 13. Glass clink with a bright spark layer at -9 dB. Positional. |
| crate break | K/Imp/impactSoft_heavy_000.ogg; MagicSpellSFX Earth stone_dry_impact_01/02; K/Rpg/dropLeather.ogg | Kenney + Magic Spell SFX | Plan 13. No wood clip exists in the repository: soft thud, dry stone crack at -8 dB, leather drop at -12 dB 0.05 s later as the rattle. Positional. |
| no energy | K/Int/error_001.ogg | Kenney interface | Plan 13. Short dry denial, local UI sound, throttled in the HUD to one per 0.2 s. |

## Generated files (all 44.1 kHz, 16-bit, mono, peak -3 dBFS)
fire_crackle_loop.wav (4.0 s, seamless loop), fire_cast.wav (0.6 s), wind_gust.wav (0.8 s), water_splash.wav (0.6 s), rain_loop.wav (4.0 s, seamless loop; reserved, not mapped to an event), steam_hiss.wav (0.8 s), frost_shimmer.wav (0.7 s), lightning_crackle.wav (0.5 s), victory_chime.wav (1.5 s).
Regenerate: `python -I tools/synth_sfx.py` (deterministic).
