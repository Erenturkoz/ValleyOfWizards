using System;
using System.Linq;
using System.Reflection;
using BuyucuArena.Audio;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;

namespace BuyucuArena.Editor
{
    public static class AudioAssetBuilder
    {
        public const string Folder = "Assets/_Project/Audio";
        public const string MixerPath = Folder + "/ArenaAudio.mixer";
        public const string BankPath = Folder + "/SoundBank.asset";
        private const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        [MenuItem("Buyucu Arena/Build Audio Assets")]
        public static void Build()
        {
            var mixer = BuildMixer();
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            bank.entries = new[]
            {
                Entry(SoundEvent.IceShatter, 0, false, Magic("I/cast_and_impact_02|I/cast_and_impact_01", -3), Magic("I/fast_impact_02", -4)),
                Entry(SoundEvent.ElectricZap, 0, false, Magic("L/zap_blast_sparkle_dark_05|L/zap_blast_sparkle_dark_08", -4), Magic("L/impact_static_light_explode_02", -6)),
                Entry(SoundEvent.Steam, 0, false, Magic("Wa/splash_whoosh_01", -4), Magic("F/fireball_burst_bright_02", -8)),
                Entry(SoundEvent.Melt, 0, false, Magic("Wa/thick_splash_02", -6), Magic("Wa/drown_drop_02", -6, 100)),
                Entry(SoundEvent.Freeze, 0, false, Magic("I/charge_impact_09|I/charge_impact_10", -5)),
                Entry(SoundEvent.Shock, 0, false, Magic("L/zap_blast_sparkle_dark_05|L/zap_blast_sparkle_dark_08", -4), Magic("L/impact_static_light_explode_02", -6)),
                Entry(SoundEvent.FlameStorm, 0, false, Magic("F/charge_explosion_wet_02", -3), Magic("F/long_hard_01", -8)),
                Entry(SoundEvent.PlayerHurt, -8, false, Layer("P/impactPunch_medium_001|P/impactPunch_heavy_002|P/impactSoft_heavy_000")),
                Entry(SoundEvent.PlayerDeath, -6, false, Layer("P/impactPunch_heavy_000"), Layer("S/explosionCrunch_000", -10), Layer("R/dropLeather", -4, 0.15f)),
                Entry(SoundEvent.Jump, -14, false, Layer("R/cloth4|R/cloth2|R/handleSmallLeather")),
                Entry(SoundEvent.Land, -14, false, Layer("P/footstep_concrete_001|P/footstep_concrete_002|R/footstep03")),
                Entry(SoundEvent.Dodge, -9, false, Layer("W/cast_air_transient_whoosh_02|W/cast_air_transient_whoosh_06|W/cast_air_transient_whoosh_08")),
                Entry(SoundEvent.LevelUp, -8, true, Layer("I/confirmation_002|I/confirmation_004"), Layer("I/maximize_005", -6)),
                Entry(SoundEvent.LevelUpRemote, -14, false, Layer("I/confirmation_002|I/confirmation_004"), Layer("I/maximize_005", -6)),
                Entry(SoundEvent.SkillTake, -10, true, Layer("I/confirmation_001"), Layer("I/pluck_001", -6)),
                Entry(SoundEvent.SkillRelease, -10, true, Layer("I/minimize_004"), Layer("I/drop_002", -6)),
                Entry(SoundEvent.SkillLocked, -12, true, Layer("I/error_003|I/error_001|I/error_005")),
                Entry(SoundEvent.CountdownBeep, -8, true, Layer("I/tick_004")),
                Entry(SoundEvent.MatchStart, -8, true, Layer("R/metalLatch"), Layer("P/impactBell_heavy_004"), Layer("I/bong_001", -4)),
                Entry(SoundEvent.Victory, -8, true, Layer("G/victory_chime"), Layer("I/confirmation_003", -8), Layer("P/impactBell_heavy_000", -12), Layer("R/handleCoins", -8, 0.3f)),
                Entry(SoundEvent.UiHover, -22, true, Layer("I/tick_001")),
                Entry(SoundEvent.UiClick, -14, true, Layer("I/click_001")),
                Entry(SoundEvent.UiBack, -14, true, Layer("I/back_001|I/back_002")),
                Entry(SoundEvent.HealthPotion, -8, false, Layer("I/glass_004", -4), Magic("Wa/drown_bubble_01", -8)),
                Entry(SoundEvent.EnergyPotion, -8, false, Layer("I/glass_003", -4), Magic("L/zap_blast_sparkle_bright_03", -9)),
                Entry(SoundEvent.CrateBreak, -6, false, Layer("P/impactSoft_heavy_000", -2), Magic("E/stone_dry_impact_01|E/stone_dry_impact_02", -8), Layer("R/dropLeather", -12, 0.05f)),
                Entry(SoundEvent.NoEnergy, -14, true, Layer("I/error_001")),
                Entry(SoundEvent.DashFire, -8, false, Magic("F/fireball_burst_bright_05|F/fireball_burst_bright_08", -6), Magic("W/cast_air_transient_whoosh_06", -9)),
                Entry(SoundEvent.DashFrost, -8, false, Magic("I/whoosh_belly_02|I/whoosh_belly_03", -6), Magic("I/fast_impact_05", -12)),
                Entry(SoundEvent.DashStorm, -8, false, Magic("L/zap_blast_sparkle_bright_06|L/zap_blast_sparkle_bright_08", -6), Magic("L/impact_static_light_explode_short_03", -10, 60)),
                Entry(SoundEvent.DashWater, -8, false, Magic("Wa/splash_whoosh_03", -6), Magic("Wa/soft_drop_02", -12)),
                Entry(SoundEvent.DashEarth, -8, false, Magic("E/magic_whoosh_01", -6), Magic("E/morph_rocks_02", -12)),
                Entry(SoundEvent.DashSlam, -4, false, Magic("E/impact_ground_rock_debris_01", -3), Magic("E/stone_dry_impact_03", -7), Layer("P/impactSoft_heavy_000", -6)),
                Entry(SoundEvent.MenuMusic, 0, false, new SoundLayer { clips = new[] { LoadClip("Assets/ThirdParty/Audio/Music/The_Old_Tower_Inn.mp3") } })
            };
            bank.spells = BuildSpellEntries();
            bank.TryGet(SoundEvent.FlameStorm, out var firestorm);
            firestorm.tier = SoundTier.Ultimate;
            firestorm.layers[1].maxSeconds = 4.5f;
            var music = bank.entries.Last();
            music.pitchRange = Vector2.one;
            music.spatialBlend = 0f;
            music.maxVoices = 1;
            EditorUtility.SetDirty(bank);
            EditorUtility.SetDirty(mixer);
            AssetDatabase.SaveAssets();
        }

        public static void ConfigureScene(bool menu)
        {
            Build();
            var old = GameObject.Find("Audio");
            if (old != null) Object.DestroyImmediate(old);
            var go = new GameObject("Audio");
            go.AddComponent<UiSounds>();
            go.AddComponent<SpellSounds>();
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            var sound = go.AddComponent<SoundPlayer>();
            sound.bank = bank;
            sound.mixer = mixer;
            sound.sfxGroup = Group(mixer, "SFX");
            sound.uiGroup = Group(mixer, "UI");
            // Separate root: MatchSounds preserves only music across scene unloads to finish its fade.
            var oldMusic = GameObject.Find("Music");
            if (oldMusic != null) Object.DestroyImmediate(oldMusic);
            var musicObject = new GameObject("Music");
            var music = musicObject.AddComponent<MusicPlayer>();
            music.musicGroup = Group(mixer, "Music");
            bank.TryGet(SoundEvent.MenuMusic, out var menuEntry);
            music.menuTrack = menuEntry.layers[0].clips[0];
            // music.matchTrack = LoadClip("Assets/ThirdParty/Audio/Music/FutureTrack.ogg");
            // MatchSounds owns scene/phase orchestration, including initial menu playback.
            music.playMenuOnStart = false;
            musicObject.AddComponent<MatchSounds>();
            EditorUtility.SetDirty(sound);
            EditorUtility.SetDirty(music);
        }

        // Keep this table synchronized with Audio/SPELL_SOUNDS.md. IDs are from SpellAssetBuilder.
        public static SpellSoundEntry[] BuildSpellEntries() => new[]
        {
            Spell(1, SoundTier.Small, Cue(-8, "F/fireball_burst_bright_03|F/fireball_burst_bright_06"), Cue(-8, "F/fireball_burst_warm_09|F/fireball_burst_warm_07")),
            Spell(2, SoundTier.Medium, Cue(-8, "F/fireball_burst_warm_03"), Cue(-3, "F/burst_impact_short_05|F/burst_impact_short_03")),
            Spell(3, SoundTier.Small, Cue(-8, "I/cast_and_impact_06|I/cast_and_impact_05"), Cue(-9, "I/fast_impact_08|I/fast_impact_07")),
            Spell(4, SoundTier.Medium, Cue(-5, "I/cast_and_impact_03|I/cast_and_impact_04"), Cue(-4, "I/cast_and_impact_11|I/cast_and_impact_12")),
            Spell(5, SoundTier.Medium, Cue(-7, "Wa/splash_whoosh_04"), Cue(-6, "Wa/thick_splash_01"), Cue(-16, "Wa/flowing_loop_02")),
            Spell(6, SoundTier.Small, Cue(-7, "L/zap_blast_sparkle_bright_03|L/zap_blast_sparkle_bright_06"), Cue(-9, "L/impact_static_light_explode_short_04|L/impact_static_light_explode_short_03")),
            Spell(7, SoundTier.Medium, Cue(-6, "W/cast_air_short_whoosh_01|W/cast_air_short_rise_whoosh_02"), Cue(-5, "W/cast_air_impact_splash_01")),
            Spell(8, SoundTier.Ultimate, Cue(-2, "F/fireball_burst_dark_01"), Cue(-2, "F/burst_impact_short_01"), castLayer: Magic("E/meteor_explosion_04", 0)),
            Spell(9, SoundTier.Ultimate, Cue(-1, "I/cast_and_impact_10"), Cue(-5, "I/cast_special_power_01"), impactAtCastMs: 0),
            Spell(10, SoundTier.Ultimate, Cue(-2, "W/cast_air_rise_loud_impact_01"), Cue(-3, "L/impact_thunder_loud_dark_02")),
            Spell(11, SoundTier.Small, Cue(-10, "F/fireball_burst_bright_08|F/fireball_burst_bright_05"), Cue(-12, "F/fireball_burst_bright_07|F/fireball_burst_bright_09"), throttle: true),
            Spell(12, SoundTier.Medium, Cue(-7, "F/burst_evolving_warm_04"), Cue(-5, "F/burst_impact_short_04"), Cue(-14, "F/long_soft_02")),
            Spell(13, SoundTier.Medium, Cue(-9, "I/whoosh_belly_02|I/whoosh_belly_03"), Cue(-6, "I/charge_impact_08"), Cue(-12, "W/frost_air_long_02"), impactAtCastMs: 0),
            Spell(14, SoundTier.Small, Cue(-9, "I/cast_and_impact_08|I/cast_and_impact_07"), Cue(-11, "I/fast_impact_06|I/fast_impact_05"), throttle: true),
            Spell(15, SoundTier.Medium, Cue(-6, "W/cast_air_rise_thump_02"), Cue(-4, "W/cast_air_impact_splash_03"), Cue(-14, "W/cast_air_long_loop_01")),
            Spell(16, SoundTier.Medium, Cue(-7, "L/zap_blast_sparkle_bright_08"), Cue(-6, "L/impact_thunder_static_warm_02"), Cue(-14, "L/loop_static_sparkle_bright_02")),
            Spell(17, SoundTier.Small, Cue(-9, "Wa/fast_ball_power_01|Wa/fast_ball_power_02"), Cue(-10, "Wa/impact_ball_01|Wa/impact_ball_03")),
            Spell(18, SoundTier.Medium, Cue(-7, "Wa/drown_bubble_01"), Cue(-6, "Wa/bubble_power_03")),
            Spell(19, SoundTier.Medium, Cue(-8, "Wa/soft_drop_02"), Cue(-7, "Wa/rise_smooth_impact_01"), Cue(-18, "Wa/flowing_loop_02")),
            Spell(20, SoundTier.Medium, Cue(-7, "Wa/splash_whoosh_03"), Cue(-5, "Wa/rise_impact_splash_01")),
            Spell(21, SoundTier.Ultimate, Cue(-2, "Wa/slow_ball_power_03"), Cue(-1, "Wa/rise_impact_wave_02"), castLayer: Magic("Wa/bubble_power_05", -4)),
            Spell(22, SoundTier.Small, Cue(-10, "E/magic_whoosh_01"), Cue(-9, "E/stone_dry_impact_01|E/stone_dry_impact_02")),
            Spell(23, SoundTier.Medium, Cue(-7, "E/magic_whoosh_02"), Cue(-4, "E/impact_ground_rock_debris_02")),
            Spell(24, SoundTier.Medium, Cue(-6, "E/rise_ground_02"), Cue(-3, "E/impact_ground_rock_debris_01")),
            Spell(25, SoundTier.Small, Cue(-9, "E/morph_rocks_02"), Cue(-11, "E/stone_dry_impact_03"), throttle: true),
            Spell(26, SoundTier.Medium, Cue(-7, "E/rise_rocks_03"), Cue(-5, "E/falling_rocks_02")),
            Spell(27, SoundTier.Ultimate, Cue(-2, "E/rise_ground_03"), Cue(-1, "E/earthquake_power_03"), castLayer: Magic("E/morph_rocks_04", -4))
        };

        private static SpellSoundEntry Spell(byte id, SoundTier tier, SoundEntry cast, SoundEntry impact,
            SoundEntry loop = null, bool throttle = false, float impactAtCastMs = -1, SoundLayer castLayer = null)
        {
            cast.tier = impact.tier = tier;
            if (castLayer != null) cast.layers = cast.layers.Concat(new[] { castLayer }).ToArray();
            if (throttle) impact.maxVoices = 2;
            if (loop != null) { loop.tier = tier; loop.maxVoices = SoundTiming.MaxLoops; }
            return new SpellSoundEntry { spellId = id, cast = cast, impact = impact, loop = loop,
                throttleImpacts = throttle, impactAtCastMs = impactAtCastMs };
        }

        private static SoundEntry Cue(float db, string names) => new()
        {
            volumeDb = 0, layers = new[] { Magic(names, db) }, pitchRange = new Vector2(0.95f, 1.05f)
        };

        private static SoundLayer Magic(string names, float db, float delayMs = 0) => new()
        {
            clips = names.Split('|').Select(n => LoadClip(MagicPath(n))).ToArray(),
            volumeDb = db, startDelayMs = delayMs
        };

        private static string MagicPath(string name)
        {
            var parts = name.Split('/');
            string prefix = parts[0] switch
            {
                "F" => "Fire/fire_spell_", "I" => "Ice/Ice_Spell_",
                "L" => "Lightning/lighting_spell_electric_", "W" => "Wind/wind_spell_",
                "Wa" => "Water/water_spell_cast_", "E" => "Earth/earth_spell_cast_",
                _ => throw new ArgumentException(name)
            };
            // Wind filenames include 'cast_' even where the shorthand table omits it.
            string stem = parts[1];
            if (parts[0] == "W" && stem == "frost_air_long_02") stem = "cast_" + stem;
            return "Assets/ThirdParty/Audio/MagicSpellSFX/" + prefix + stem + ".ogg";
        }
        private static SoundEntry Entry(SoundEvent e, float db, bool ui, params SoundLayer[] layers) => new()
        {
            soundEvent = e, volumeDb = db, ui = ui, spatialBlend = ui ? 0f : 1f,
            layers = layers, maxVoices = 3, pitchRange = new Vector2(0.94f, 1.06f)
        };

        private static SoundLayer Layer(string names, float db = 0f, float delay = 0f) => new()
        {
            clips = names.Split('|').Select(n => LoadClip(ClipPath(n))).ToArray(), volumeDb = db, delay = delay
        };

        private static string ClipPath(string name)
        {
            // Event entries may also use Magic Spell SFX shorthand (e.g. the dodge whoosh "W/...").
            if (name.StartsWith("W/", StringComparison.Ordinal)) return MagicPath(name);
            string folder = name[0] switch
            {
                'G' => "Assets/_Project/Audio/Generated/",
                'S' => "Assets/ThirdParty/Audio/Kenney/SciFiSounds/",
                'I' => "Assets/ThirdParty/Audio/Kenney/InterfaceSounds/",
                'R' => "Assets/ThirdParty/Audio/Kenney/RPGAudio/",
                'P' => "Assets/ThirdParty/Audio/Kenney/ImpactSounds/",
                _ => throw new ArgumentException(name)
            };
            return folder + name.Substring(2) + (name[0] == 'G' ? ".wav" : ".ogg");
        }

        private static AudioClip LoadClip(string path)
        {
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is AudioImporter importer && AudioImportPostprocessor.Configure(importer))
                importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path)
                ?? throw new InvalidOperationException($"[AudioAssetBuilder] Missing clip: {path}");
        }

        private static AudioMixerGroup Group(AudioMixer mixer, string name) =>
            mixer.FindMatchingGroups(name).Single(g => g.name == name);

        // Unity has no public mixer authoring API. Keep reflection isolated here; never write asset YAML.
        // API signatures: Unity-Technologies/UnityCsReference, AudioMixerController.cs.
        private static AudioMixer BuildMixer()
        {
            var type = AppDomain.CurrentDomain.GetAssemblies()
                .Select(a => a.GetType("UnityEditor.Audio.AudioMixerController")).FirstOrDefault(t => t != null)
                ?? throw new NotSupportedException("Unity AudioMixerController authoring API was not found.");
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath)
                ?? (AudioMixer)Call(type, null, "CreateMixerControllerAtPath", MixerPath);
            var master = type.GetProperty("masterGroup", Flags)?.GetValue(mixer)
                ?? throw new MissingMemberException(type.FullName, "masterGroup");
            object EnsureGroup(string name, object parent)
            {
                object group = mixer.FindMatchingGroups(name).FirstOrDefault(g => g.name == name);
                group ??= Call(type, mixer, "CreateNewGroup", name, false);
                Call(type, mixer, "AddChildToParent", group, parent);
                EditorUtility.SetDirty((Object)group);
                EditorUtility.SetDirty((Object)parent);
                return group;
            }
            var music = EnsureGroup("Music", master);
            var sfx = EnsureGroup("SFX", master);
            EnsureGroup("UI", sfx);
            var property = type.GetProperty("exposedParameters", Flags)
                ?? throw new MissingMemberException(type.FullName, "exposedParameters");
            var elementType = property.PropertyType.GetElementType();
            var exposed = Array.CreateInstance(elementType, 3);
            var groups = new[] { master, music, sfx };
            var names = new[] { "MasterVolume", "MusicVolume", "SfxVolume" };
            for (int i = 0; i < groups.Length; i++)
            {
                object parameter = Activator.CreateInstance(elementType);
                elementType.GetField("guid", Flags).SetValue(parameter, Call(groups[i].GetType(), groups[i], "GetGUIDForVolume"));
                elementType.GetField("name", Flags).SetValue(parameter, names[i]);
                exposed.SetValue(parameter, i);
            }
            property.SetValue(mixer, exposed);
            EditorUtility.SetDirty(mixer);
            return mixer;
        }

        private static object Call(Type type, object target, string method, params object[] args)
        {
            var info = type.GetMethods(Flags).SingleOrDefault(m => m.Name == method && m.GetParameters().Length == args.Length)
                ?? throw new MissingMethodException(type.FullName, method);
            return info.Invoke(target, args);
        }
    }

    public sealed class AudioImportPostprocessor : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (assetPath.StartsWith("Assets/ThirdParty/Audio/", StringComparison.Ordinal)
                || assetPath.StartsWith("Assets/_Project/Audio/Generated/", StringComparison.Ordinal))
                Configure((AudioImporter)assetImporter);
        }

        public static AudioClipLoadType LoadTypeFor(float seconds, bool loop, bool music = false) =>
            music || seconds > 6f ? AudioClipLoadType.Streaming :
            loop || seconds > 3f ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;

        // Read Ogg/Vorbis granule positions even during first import, when no AudioClip exists yet.
        // This avoids recursive asset loading and makes the import rule independent of import order.
        private static float OggDuration(string path)
        {
            byte[] data = System.IO.File.ReadAllBytes(path);
            uint rate = 0;
            long lastGranule = 0;
            for (int offset = 0; offset + 27 <= data.Length;)
            {
                if (data[offset] != 'O' || data[offset + 1] != 'g' || data[offset + 2] != 'g' || data[offset + 3] != 'S') break;
                int segments = data[offset + 26];
                if (offset + 27 + segments > data.Length) break;
                int body = offset + 27 + segments;
                int size = 0;
                for (int i = 0; i < segments; i++) size += data[offset + 27 + i];
                if (body + size > data.Length) break;
                if (rate == 0 && size >= 16 && data[body] == 1 && data[body + 1] == 'v' && data[body + 2] == 'o')
                    rate = BitConverter.ToUInt32(data, body + 12);
                long granule = BitConverter.ToInt64(data, offset + 6);
                if (granule > lastGranule) lastGranule = granule;
                offset = body + size;
            }
            return rate == 0 ? 0f : (float)((double)lastGranule / rate);
        }

        private static float WavDuration(string path)
        {
            using var stream = System.IO.File.OpenRead(path);
            using var reader = new System.IO.BinaryReader(stream);
            if (stream.Length < 12 || reader.ReadUInt32() != 0x46464952) return 0f;
            reader.ReadUInt32();
            if (reader.ReadUInt32() != 0x45564157) return 0f;
            uint bytesPerSecond = 0, dataBytes = 0;
            while (stream.Position + 8 <= stream.Length)
            {
                uint kind = reader.ReadUInt32(), size = reader.ReadUInt32();
                long next = stream.Position + size + (size & 1);
                if (next > stream.Length) break;
                if (kind == 0x20746d66 && size >= 16)
                {
                    reader.ReadUInt16();
                    reader.ReadUInt16();
                    reader.ReadUInt32();
                    bytesPerSecond = reader.ReadUInt32();
                }
                else if (kind == 0x61746164) dataBytes = size;
                stream.Position = next;
            }
            return bytesPerSecond == 0 ? 0f : (float)dataBytes / bytesPerSecond;
        }

        internal static bool Configure(AudioImporter importer)
        {
            bool music = importer.assetPath.StartsWith("Assets/ThirdParty/Audio/Music/", StringComparison.Ordinal);
            var settings = importer.defaultSampleSettings;
            float seconds = importer.assetPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                ? OggDuration(importer.assetPath) : importer.assetPath.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)
                    ? WavDuration(importer.assetPath) : 0f; // The remaining MP3 is streamed music.
            bool loop = importer.assetPath.IndexOf("loop", StringComparison.OrdinalIgnoreCase) >= 0 ||
                importer.assetPath.EndsWith("fire_spell_long_soft_02.ogg", StringComparison.Ordinal) ||
                importer.assetPath.EndsWith("wind_spell_cast_frost_air_long_02.ogg", StringComparison.Ordinal);
            var loadType = LoadTypeFor(seconds, loop, music);
            // Unity's Normalize (on by default with Force To Mono) peak-normalises every clip, which would
            // erase the loudness differences the spell tiers rely on (light small spells, heavy ultimates).
            var serialized = new SerializedObject(importer);
            var normalize = serialized.FindProperty("m_Normalize");
            bool normalized = normalize != null && normalize.boolValue;
            if (settings.loadType == loadType && importer.forceToMono == !music && !normalized) return false;
            settings.loadType = loadType;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = !music;
            if (normalized)
            {
                normalize.boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            return true;
        }
    }
}
