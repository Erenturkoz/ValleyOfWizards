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
            public SoundEntry Entry;
            public double Begin;
            public float Gain;
            public bool Loop;
            public double FadeOut = double.PositiveInfinity;
            public float FadeFrom;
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
            StopAll();
        }
        private void OnDestroy()
        {
            StopAll();
            if (Instance == this) Instance = null;
        }

        /// <summary>Immediately stops and releases all voices, including scheduled and fading loops.</summary>
        public void StopAll()
        {
            if (_slots == null) return;
            foreach (var slot in _slots)
            {
                if (slot.Source != null)
                {
                    slot.Source.Stop();
                    slot.Source.clip = null;
                    slot.Source.loop = false;
                }
                slot.Until = 0;
                slot.Entry = null;
                slot.Voice = 0;
                slot.Loop = false;
                slot.FadeOut = double.PositiveInfinity;
            }
        }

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
            foreach (var layer in entry.layers)
            {
                if (layer == null || layer.clips == null || layer.clips.Length == 0) return Missing(e);
                foreach (var clip in layer.clips) if (clip == null) return Missing(e);
            }
            bool priority = entry.ui || e == SoundEvent.MatchStart || e == SoundEvent.Victory ||
                e == SoundEvent.CountdownBeep || e == SoundEvent.SkillTake ||
                e == SoundEvent.SkillRelease || e == SoundEvent.SkillLocked;
            return TryPlayEntry(entry, at, local, false, 0f, priority) != 0;
        }

        public int ActiveLoops
        {
            get
            {
                if (_slots == null) return 0;
                var voices = new HashSet<int>();
                double now = AudioSettings.dspTime;
                foreach (var slot in _slots)
                    if (slot.Loop && slot.Until > now) voices.Add(slot.Voice);
                return voices.Count;
            }
        }

        public int ActiveVoices(SoundEntry entry)
        {
            if (_slots == null) return 0;
            var voices = new HashSet<int>();
            double now = AudioSettings.dspTime;
            foreach (var slot in _slots)
                if (slot.Entry == entry && slot.Until > now) voices.Add(slot.Voice);
            return voices.Count;
        }

        /// <summary>Returns a handle for a complete voice, or zero when capacity is exhausted.</summary>
        public int TryPlayEntry(SoundEntry entry, Vector3? at = null, bool local = false,
            bool loop = false, float delayMs = 0f, bool priority = false)
        {
            if (entry == null || entry.layers == null || entry.layers.Length == 0) return 0;
            EnsurePool();
            if (loop && ActiveLoops >= SoundTiming.MaxLoops) return 0;
            if (ActiveVoices(entry) >= Mathf.Max(1, entry.maxVoices)) return 0;
            int capacity = priority ? _slots.Length : Mathf.Max(0, _slots.Length - ReservedSources);
            int free = 0;
            double now = AudioSettings.dspTime;
            for (int i = 0; i < capacity; i++) if (_slots[i].Until <= now) free++;
            if (free < entry.layers.Length) return 0;
            foreach (var layer in entry.layers)
            {
                if (layer == null || layer.clips == null || layer.clips.Length == 0) return 0;
                foreach (var clip in layer.clips) if (clip == null) return 0;
            }
            float pitch = loop ? 1f : entry.PickPitch();
            int voice = ++_nextVoice;
            double start = now + 0.02 + Mathf.Max(0f, delayMs) / 1000d;
            int index = 0;
            foreach (var layer in entry.layers)
            {
                while (_slots[index].Until > now) index++;
                var slot = _slots[index++];
                var clip = layer.PickClip();
                var source = slot.Source;
                source.Stop();
                source.clip = clip;
                source.loop = loop;
                source.pitch = pitch;
                slot.Gain = Mathf.Clamp01(Mathf.Pow(10f, (entry.volumeDb + layer.volumeDb) / 20f));
                source.volume = loop ? 0f : slot.Gain;
                source.spatialBlend = !at.HasValue ? 0f : local ? Mathf.Min(0.3f, entry.spatialBlend) : entry.spatialBlend;
                source.transform.position = at ?? transform.position;
                source.outputAudioMixerGroup = entry.ui ? uiGroup : sfxGroup;
                slot.Event = entry.soundEvent;
                slot.Entry = entry;
                slot.Voice = voice;
                slot.Loop = loop;
                slot.FadeOut = double.PositiveInfinity;
                slot.Begin = start + Mathf.Max(0f, layer.delay) + Mathf.Max(0f, layer.startDelayMs) / 1000d;
                slot.Until = loop ? double.PositiveInfinity : slot.Begin + SoundTiming.Duration(clip.length, pitch, entry.tier, layer.maxSeconds);
                source.PlayScheduled(slot.Begin);
                if (!loop) source.SetScheduledEndTime(slot.Until);
            }
            return voice;
        }

        public void StopVoice(int voice)
        {
            if (_slots == null || voice == 0) return;
            double now = AudioSettings.dspTime;
            foreach (var slot in _slots)
            {
                if (slot.Voice != voice || slot.Until <= now || slot.FadeOut <= now) continue;
                if (slot.Begin > now)
                {
                    slot.Source.Stop();
                    slot.Until = 0;
                    slot.Entry = null;
                    continue;
                }
                slot.FadeFrom = slot.Source.volume;
                slot.FadeOut = now;
                slot.Until = System.Math.Min(slot.Until, now + SoundTiming.LoopFade);
                slot.Source.SetScheduledEndTime(slot.Until);
            }
        }

        private void Update()
        {
            if (_slots == null) return;
            double now = AudioSettings.dspTime;
            foreach (var slot in _slots)
            {
                if (slot.Entry == null) continue;
                if (slot.Until <= now)
                {
                    slot.Source.Stop();
                    slot.Entry = null;
                    continue;
                }
                if (now < slot.Begin) continue;
                if (slot.FadeOut <= now)
                    slot.Source.volume = slot.FadeFrom * Mathf.Clamp01((float)(slot.Until - now) / SoundTiming.LoopFade);
                else if (slot.Loop)
                    slot.Source.volume = slot.Gain * Mathf.Clamp01((float)(now - slot.Begin) / SoundTiming.LoopFade);
                else
                    slot.Source.volume = slot.Gain * SoundTiming.TailGain((float)(slot.Until - now));
            }
        }
        private bool Missing(SoundEvent e)
        {
            if (_warned.Add(e)) Debug.LogWarning($"[SoundPlayer] Missing clip or entry for {e}.", this);
            return false;
        }
    }
}
