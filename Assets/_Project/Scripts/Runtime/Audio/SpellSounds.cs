using System;
using System.Collections.Generic;
using BuyucuArena.Elements;
using BuyucuArena.Spells;
using UnityEngine;

namespace BuyucuArena.Audio
{
    /// <summary>One cast, independent of spell corrections and pellet index, like the visual volley.</summary>
    public readonly struct CastSoundKey : IEquatable<CastSoundKey>
    {
        public readonly int Caster;
        public readonly byte Sequence;
        public CastSoundKey(int caster, byte sequence) { Caster = caster; Sequence = sequence; }
        public bool Equals(CastSoundKey other) => Caster == other.Caster && Sequence == other.Sequence;
        public override bool Equals(object obj) => obj is CastSoundKey other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Caster, Sequence);
    }

    /// <summary>Short cosmetic history; expiry permits reuse of the byte sequence after wrapping.</summary>
    public sealed class CastSoundHistory
    {
        private readonly Dictionary<CastSoundKey, double> _until = new();
        public bool TryAccept(CastSoundKey key, double now)
        {
            if (_until.TryGetValue(key, out double until) && now < until) return false;
            _until[key] = now + 2d;
            return true;
        }
        public void Clear() => _until.Clear();
    }

    public sealed class SpellSounds : MonoBehaviour
    {
        public SpellKit[] kits = Array.Empty<SpellKit>();
        private readonly CastSoundHistory _casts = new();

        private void OnEnable()
        {
            SpellWorld.CastVisualDetailed += OnCast;
            SpellWorld.ImpactVisualStarted += OnImpact;
            ReactionEvents.OnReaction += OnReaction;
        }
        private void OnDisable()
        {
            SpellWorld.CastVisualDetailed -= OnCast;
            SpellWorld.ImpactVisualStarted -= OnImpact;
            ReactionEvents.OnReaction -= OnReaction;
            _casts.Clear();
        }
        private void OnCast(SpellDefinition spell, Vector3 point, int caster, byte? sequence, bool local)
        {
            // The owner's confirmation is already suppressed at the shared visual dispatch.
            // Area RPCs have no sequence: they use that same owner suppression, not a guessed key.
            if (sequence.HasValue && !_casts.TryAccept(new CastSoundKey(caster, sequence.Value), Time.unscaledTimeAsDouble)) return;
            SoundPlayer.Play(CastFor(spell.Element), point, local);
        }
        private void OnImpact(SpellDefinition spell, Vector3 point)
        {
            bool ultimate = false;
            foreach (var kit in kits)
                if (kit != null && kit.UltimateSpellId == spell.Id) { ultimate = true; break; }
            SoundPlayer.Play(ultimate ? SoundEvent.ExplosionBig : ImpactFor(spell.Element), point);
        }
        public static SoundEvent CastFor(ElementKind element) => element switch
        {
            ElementKind.Fire => SoundEvent.CastFire,
            ElementKind.Frost => SoundEvent.CastFrost,
            ElementKind.Lightning => SoundEvent.CastLightning,
            ElementKind.Wind => SoundEvent.CastWind,
            ElementKind.Water => SoundEvent.CastWater,
            _ => SoundEvent.CastGeneric
        };
        public static SoundEvent ImpactFor(ElementKind element) => element switch
        {
            ElementKind.Fire => SoundEvent.ExplosionBig,
            ElementKind.Frost => SoundEvent.IceShatter,
            ElementKind.Lightning => SoundEvent.ElectricZap,
            _ => SoundEvent.ImpactSmall
        };
        private void OnReaction(byte id, Vector3 point, int triggerer, int target)
        {
            // SpellAssetBuilder reaction IDs: Shatter, Melt, Freeze, Electrocute, Steam, Firestorm.
            SoundEvent? sound = id switch
            {
                1 => SoundEvent.IceShatter, 2 => SoundEvent.Steam, 3 => SoundEvent.Freeze,
                4 => SoundEvent.Shock, 5 => SoundEvent.Steam, 6 => SoundEvent.FlameStorm,
                _ => null
            };
            if (sound.HasValue) SoundPlayer.Play(sound.Value, point);
        }
    }
}
