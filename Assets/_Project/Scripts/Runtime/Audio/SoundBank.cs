using System;
using UnityEngine;

namespace BuyucuArena.Audio
{
    [Serializable]
    public sealed class SoundLayer
    {
        public AudioClip[] clips = Array.Empty<AudioClip>();
        public float volumeDb;
        [Min(0f)] public float delay;

        public AudioClip PickClip() => clips == null || clips.Length == 0
            ? null : clips[UnityEngine.Random.Range(0, clips.Length)];
    }

    [Serializable]
    public sealed class SoundEntry
    {
        public SoundEvent soundEvent;
        public SoundLayer[] layers = Array.Empty<SoundLayer>();
        public float volumeDb = -6f;
        public Vector2 pitchRange = new(0.94f, 1.06f);
        [Range(0f, 1f)] public float spatialBlend = 1f;
        [Min(1)] public int maxVoices = 3;
        public bool ui;

        public float PickPitch()
        {
            float low = Mathf.Clamp(pitchRange.x, 0.1f, 3f);
            float high = Mathf.Clamp(pitchRange.y, low, 3f);
            return UnityEngine.Random.Range(low, high);
        }
    }

    [CreateAssetMenu(menuName = "Buyucu Arena/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public SoundEntry[] entries = Array.Empty<SoundEntry>();

        public bool TryGet(SoundEvent soundEvent, out SoundEntry entry)
        {
            // Small fixed table; no stale dictionary when entries are edited in the inspector.
            if (entries != null)
                foreach (var candidate in entries)
                    if (candidate != null && candidate.soundEvent == soundEvent)
                    {
                        entry = candidate;
                        return true;
                    }
            entry = null;
            return false;
        }
    }
}
