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
                Entry(SoundEvent.CastFire, -6, false, Layer("G/fire_cast"), Layer("S/laserLarge_000", -8)),
                Entry(SoundEvent.CastFrost, -6, false, Layer("G/frost_shimmer"), Layer("I/glass_004", -6)),
                Entry(SoundEvent.CastLightning, -6, false, Layer("S/laserRetro_000"), Layer("G/lightning_crackle", -4)),
                Entry(SoundEvent.CastWind, -6, false, Layer("G/wind_gust"), Layer("R/cloth1", -8)),
                Entry(SoundEvent.CastWater, -6, false, Layer("G/water_splash"), Layer("S/slime_000", -8)),
                Entry(SoundEvent.CastGeneric, -6, false, Layer("S/laserSmall_000|S/forceField_000")),
                Entry(SoundEvent.ImpactSmall, -10, false, Layer("P/impactSoft_medium_000|P/impactSoft_medium_001|P/impactGeneric_light_000")),
                Entry(SoundEvent.ExplosionBig, -8, false, Layer("S/explosionCrunch_004|S/explosionCrunch_003"), Layer("S/lowFrequency_explosion_000", -4), Layer("P/impactBell_heavy_000", -14)),
                Entry(SoundEvent.IceShatter, -8, false, Layer("P/impactGlass_heavy_001|P/impactGlass_medium_000"), Layer("I/glass_004", -8)),
                Entry(SoundEvent.ElectricZap, -8, false, Layer("S/laserRetro_002|S/laserSmall_004"), Layer("I/glitch_001", -8), Layer("G/lightning_crackle", -8)),
                Entry(SoundEvent.Steam, -8, false, Layer("G/steam_hiss"), Layer("S/forceField_002", -10)),
                Entry(SoundEvent.Freeze, -8, false, Layer("I/glass_003|P/impactGlass_light_001"), Layer("G/frost_shimmer", -4)),
                Entry(SoundEvent.Shock, -8, false, Layer("S/laserRetro_004"), Layer("I/glitch_002", -6), Layer("G/lightning_crackle", -6)),
                Entry(SoundEvent.FlameStorm, -8, false, Layer("G/fire_cast"), Layer("S/explosionCrunch_000", -8)),
                Entry(SoundEvent.PlayerHurt, -8, false, Layer("P/impactPunch_medium_001|P/impactPunch_heavy_002|P/impactSoft_heavy_000")),
                Entry(SoundEvent.PlayerDeath, -6, false, Layer("P/impactPunch_heavy_000"), Layer("S/explosionCrunch_000", -10), Layer("R/dropLeather", -4, 0.15f)),
                Entry(SoundEvent.Jump, -14, false, Layer("R/cloth4|R/cloth2|R/handleSmallLeather")),
                Entry(SoundEvent.Land, -14, false, Layer("P/footstep_concrete_001|P/footstep_concrete_002|R/footstep03")),
                Entry(SoundEvent.Dodge, -10, false, Layer("R/cloth1|R/knifeSlice|R/clothBelt")),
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
                Entry(SoundEvent.MenuMusic, 0, false, new SoundLayer { clips = new[] { LoadClip("Assets/ThirdParty/Audio/Music/The_Old_Tower_Inn.mp3") } })
            };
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
            var spells = go.AddComponent<SpellSounds>();
            string[] kitGuids = AssetDatabase.FindAssets("t:SpellKit", new[] { "Assets/_Project" });
            spells.kits = kitGuids.Select(guid => AssetDatabase.LoadAssetAtPath<BuyucuArena.Spells.SpellKit>(
                AssetDatabase.GUIDToAssetPath(guid))).ToArray();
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

        internal static bool Configure(AudioImporter importer)
        {
            bool music = importer.assetPath.StartsWith("Assets/ThirdParty/Audio/Music/", StringComparison.Ordinal);
            var settings = importer.defaultSampleSettings;
            var loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType == loadType && importer.forceToMono == !music) return false;
            settings.loadType = loadType;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = !music;
            return true;
        }
    }
}
