using System.Collections.Generic;
using BuyucuArena.UI;
using UnityEngine;
using UnityEngine.Audio;

namespace BuyucuArena.Audio
{
    /// <summary>Scene-owned fixed source pool. A voice is one event, including all its layers.</summary>
    public sealed class SoundPlayer : MonoBehaviour
    {
        public static SoundPlayer Instance { get; private set; }
        public SoundBank bank;
        public AudioMixer mixer;
        public AudioMixerGroup sfxGroup;
        public AudioMixerGroup uiGroup;
        [Min(1)] public int poolSize = 24;

        private sealed class Slot
        {
            public AudioSource Source;
            public double Until;
            public int Voice;
            public SoundEvent Event;
        }

        private Slot[] _slots;
        private const int ReservedSources = 4;
        private int _nextVoice;
        private readonly HashSet<SoundEvent> _warned = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            EnsurePool();
        }

        private void OnEnable() => GameSettings.Changed += ApplyVolumes;
        private void Start() => ApplyVolumes(); // AudioMixer.SetFloat must run after Awake/OnEnable.
        private void OnDisable()
        {
            GameSettings.Changed -= ApplyVolumes;
            if (_slots == null) return;
            foreach (var slot in _slots) { slot.Source.Stop(); slot.Until = 0; }
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public static void Play(SoundEvent e, Vector3? at = null, bool local = false)
        {
            if (Instance != null && Instance.isActiveAndEnabled) Instance.TryPlay(e, at, local);
        }

        public void ApplyVolumes()
        {
            if (mixer == null) return;
            mixer.SetFloat("MasterVolume", VolumeMath.LinearToDb(GameSettings.GetVolume(VolumeChannel.Master)));
            mixer.SetFloat("MusicVolume", VolumeMath.LinearToDb(GameSettings.GetVolume(VolumeChannel.Music)));
            mixer.SetFloat("SfxVolume", VolumeMath.LinearToDb(GameSettings.GetVolume(VolumeChannel.Sfx)));
        }

        private void EnsurePool()
        {
            if (_slots != null) return;
            _slots = new Slot[Mathf.Max(1, poolSize)];
            for (int i = 0; i < _slots.Length; i++)
            {
                var child = new GameObject($"Sound {i:00}");
                child.transform.SetParent(transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 2f;
                source.maxDistance = 45f;
                _slots[i] = new Slot { Source = source };
            }
        }

        public int ActiveVoices(SoundEvent e)
        {
            if (_slots == null) return 0;
            int count = 0;
            double now = AudioSettings.dspTime;
            for (int i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot.Until <= now || slot.Event != e) continue;
                bool seen = false;
                for (int j = 0; j < i; j++)
                    if (_slots[j].Until > now && _slots[j].Voice == slot.Voice) { seen = true; break; }
                if (!seen) count++;
            }
            return count;
        }

        /// <summary>Drops whole requests when either the event cap or source capacity is exhausted.</summary>
        public bool TryPlay(SoundEvent e, Vector3? at = null, bool local = false)
        {
            if (bank == null || !bank.TryGet(e, out var entry) || entry.layers == null || entry.layers.Length == 0)
                return Missing(e);
            EnsurePool();
            if (ActiveVoices(e) >= Mathf.Max(1, entry.maxVoices)) return false;
            bool priority = entry.ui || e == SoundEvent.MatchStart || e == SoundEvent.Victory ||
                e == SoundEvent.CountdownBeep || e == SoundEvent.SkillTake ||
                e == SoundEvent.SkillRelease || e == SoundEvent.SkillLocked;
            // The last four sources are never available to combat, including layered requests.
            int capacity = priority ? _slots.Length : Mathf.Max(0, _slots.Length - ReservedSources);
            int free = 0;
            double now = AudioSettings.dspTime;
            for (int i = 0; i < capacity; i++) if (_slots[i].Until <= now) free++;
            if (free < entry.layers.Length) return false;
            // Validate the entire event before starting any layer.
            foreach (var layer in entry.layers)
            {
                if (layer == null || layer.clips == null || layer.clips.Length == 0) return Missing(e);
                foreach (var clip in layer.clips) if (clip == null) return Missing(e);
            }
            float pitch = entry.PickPitch();
            int voice = ++_nextVoice;
            double start = now + 0.02;
            int index = 0;
            foreach (var layer in entry.layers)
            {
                while (_slots[index].Until > now) index++;
                var slot = _slots[index++];
                var clip = layer.PickClip();
                var source = slot.Source;
                source.Stop();
                source.clip = clip;
                source.pitch = pitch;
                source.volume = Mathf.Clamp01(Mathf.Pow(10f, (entry.volumeDb + layer.volumeDb) / 20f));
                source.spatialBlend = !at.HasValue ? 0f : local ? Mathf.Min(0.3f, entry.spatialBlend) : entry.spatialBlend;
                source.transform.position = at ?? transform.position;
                source.outputAudioMixerGroup = entry.ui ? uiGroup : sfxGroup;
                slot.Event = e;
                slot.Voice = voice;
                double begin = start + Mathf.Max(0f, layer.delay);
                slot.Until = begin + clip.length / pitch;
                source.PlayScheduled(begin);
            }
            return true;
        }

        private bool Missing(SoundEvent e)
        {
            if (_warned.Add(e)) Debug.LogWarning($"[SoundPlayer] Missing clip or entry for {e}.", this);
            return false;
        }
    }
}
