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
        [Min(0f)] public float startDelayMs;
        [Min(0f)] public float maxSeconds;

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
        public SoundTier tier = SoundTier.Medium;

        public float PickPitch()
        {
            float low = Mathf.Clamp(pitchRange.x, 0.1f, 3f);
            float high = Mathf.Clamp(pitchRange.y, low, 3f);
            return UnityEngine.Random.Range(low, high);
        }
    }

    public enum SoundTier { Small, Medium, Ultimate }

    public static class SoundTiming
    {
        public const float TailFade = 0.15f;
        public const float LoopFade = 0.3f;
        public const int MaxLoops = 4;
        public static float Limit(SoundTier tier) => tier switch
        {
            SoundTier.Small => 1.2f, SoundTier.Ultimate => 5f, _ => 2.5f
        };
        public static float Duration(float clipSeconds, float pitch, SoundTier tier, float layerLimit = 0f) =>
            Mathf.Min(clipSeconds / Mathf.Max(0.1f, pitch),
                layerLimit > 0f ? Mathf.Min(layerLimit, Limit(tier)) : Limit(tier));
        public static float TailGain(float remaining) => Mathf.Clamp01(remaining / TailFade);
    }

    [Serializable]
    public sealed class SpellSoundEntry
    {
        public byte spellId;
        public SoundEntry cast;
        public SoundEntry impact;
        public SoundEntry loop;
        // Negative means authoritative impact; otherwise milliseconds relative to cast.
        public float impactAtCastMs = -1f;
        public bool throttleImpacts;
    }

    [CreateAssetMenu(menuName = "Buyucu Arena/Sound Bank")]
    public sealed class SoundBank : ScriptableObject
    {
        public SoundEntry[] entries = Array.Empty<SoundEntry>();
        public SpellSoundEntry[] spells = Array.Empty<SpellSoundEntry>();

        public bool TryGetSpell(byte id, out SpellSoundEntry entry)
        {
            if (spells != null)
                foreach (var candidate in spells)
                    if (candidate != null && candidate.spellId == id) { entry = candidate; return true; }
            entry = null;
            return false;
        }

        public bool TryGetSpell(BuyucuArena.Spells.SpellDefinition spell, out SpellSoundEntry entry)
        {
            if (spell == null) { entry = null; return false; }
            if (TryGetSpell(spell.Id, out entry)) return true;
            byte fallback = spell.Element switch
            {
                BuyucuArena.Elements.ElementKind.Water => 5,
                BuyucuArena.Elements.ElementKind.Earth => spell.Kind == BuyucuArena.Spells.SpellKind.Projectile ? (byte)4 : (byte)2,
                _ => 0
            };
            return fallback != 0 && TryGetSpell(fallback, out entry);
        }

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
