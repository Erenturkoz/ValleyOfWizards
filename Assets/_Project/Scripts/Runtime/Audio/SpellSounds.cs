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
        private readonly CastSoundHistory _casts = new();
        private readonly ImpactSoundHistory _impacts = new();
        private readonly List<ZoneVoice> _zones = new();
        private readonly List<(GameObject visual, int voice)> _areas = new();
        private sealed class ZoneVoice
        {
            public int Voice, Id = -1;
            public byte Kind;
            public Vector3 Point;
            public float BindUntil;
        }

        private void OnEnable()
        {
            SpellWorld.CastVisualDetailed += OnCast;
            SpellWorld.ImpactVisualStarted += OnImpact;
            SpellWorld.LingeringVisualStarted += OnLingering;
            SpellWorld.VisualsCleared += Clear;
            ReactionEvents.OnReaction += OnReaction;
        }
        private void OnDisable()
        {
            SpellWorld.CastVisualDetailed -= OnCast;
            SpellWorld.ImpactVisualStarted -= OnImpact;
            SpellWorld.LingeringVisualStarted -= OnLingering;
            SpellWorld.VisualsCleared -= Clear;
            ReactionEvents.OnReaction -= OnReaction;
            Clear();
        }
        private void Clear()
        {
            var player = SoundPlayer.Instance;
            if (player != null)
            {
                foreach (var zone in _zones) player.StopVoice(zone.Voice);
                foreach (var area in _areas) player.StopVoice(area.voice);
            }
            _zones.Clear();
            _areas.Clear();
            _casts.Clear();
            _impacts.Clear();
        }
        private void OnCast(SpellDefinition spell, Vector3 point, int caster, byte? sequence, bool local, Vector3 target)
        {
            // Owner confirmation is suppressed at the shared visual dispatch. Pellet index and
            // corrected spell/position never enter the key. Areas use the same owner suppression.
            if (sequence.HasValue && !_casts.TryAccept(new CastSoundKey(caster, sequence.Value), Time.unscaledTimeAsDouble)) return;
            var player = SoundPlayer.Instance;
            if (player == null || player.bank == null || !player.bank.TryGetSpell(spell.Id, out var sound)) return;
            player.TryPlayEntry(sound.cast, point, local);
            // Blizzard and GlacialAge contain a baked-in swell: start their landing layer at cast.
            if (sound.impactAtCastMs >= 0f)
                player.TryPlayEntry(sound.impact, target, delayMs: sound.impactAtCastMs);
        }
        private void OnImpact(SpellDefinition spell, Vector3 point)
        {
            var player = SoundPlayer.Instance;
            if (player == null || player.bank == null || !player.bank.TryGetSpell(spell.Id, out var sound)) return;
            if (sound.impactAtCastMs < 0f && (!sound.throttleImpacts ||
                _impacts.TryAccept(spell.Id, Time.unscaledTimeAsDouble)))
                player.TryPlayEntry(sound.impact, point);
            // LavaPool is the only mapped spell with a server-owned persistent zone.
            // Other lingering area beds follow the client visual lifetime below.
            if (spell.LeavesZone != null && sound.loop != null)
                TrackZone(player.TryPlayEntry(sound.loop, point, loop: true), spell.LeavesZone.Kind, point);
        }
        private void OnLingering(SpellDefinition spell, Vector3 point, GameObject visual)
        {
            if (spell.LeavesZone != null) return;
            var player = SoundPlayer.Instance;
            if (player == null || player.bank == null || !player.bank.TryGetSpell(spell.Id, out var sound) || sound.loop == null) return;
            int voice = player.TryPlayEntry(sound.loop, point, loop: true);
            if (voice != 0) _areas.Add((visual, voice));
        }
        private void TrackZone(int voice, byte kind, Vector3 point)
        {
            if (voice != 0) _zones.Add(new ZoneVoice { Voice = voice, Kind = kind, Point = point,
                BindUntil = Time.unscaledTime + 0.5f });
        }
        private void Update()
        {
            var player = SoundPlayer.Instance;
            if (player == null) return;
            for (int i = _areas.Count - 1; i >= 0; i--)
            {
                if (_areas[i].visual != null) continue;
                player.StopVoice(_areas[i].voice);
                _areas.RemoveAt(i);
            }
            var world = ZoneWorld.Instance;
            for (int i = _zones.Count - 1; i >= 0; i--)
            {
                var voice = _zones[i];
                bool found = false;
                if (world != null && world.IsClientStarted)
                    for (int z = world.Zones.Count - 1; z >= 0; z--)
                    {
                        var zone = world.Zones[z];
                        if (zone.Kind != voice.Kind || (voice.Id >= 0 ? zone.Id != voice.Id :
                            (zone.Center - voice.Point).sqrMagnitude > 0.0625f)) continue;
                        voice.Id = zone.Id;
                        found = true;
                        break;
                    }
                if (found || (voice.Id < 0 && Time.unscaledTime < voice.BindUntil)) continue;
                player.StopVoice(voice.Voice);
                _zones.RemoveAt(i);
            }
        }
        public static SoundEvent? ReactionFor(byte id) => id switch
        {
            1 => SoundEvent.IceShatter, 2 => SoundEvent.Melt, 3 => SoundEvent.Freeze,
            4 => SoundEvent.Shock, 5 => SoundEvent.Steam, 6 => SoundEvent.FlameStorm,
            _ => null
        };
        private void OnReaction(byte id, Vector3 point, int triggerer, int target)
        {
            var sound = ReactionFor(id);
            var player = SoundPlayer.Instance;
            if (!sound.HasValue || player == null) return;
            if (id == 6 && player.bank != null && player.bank.TryGet(sound.Value, out var entry))
                TrackZone(player.TryPlayEntry(entry, point), 2, point);
            else SoundPlayer.Play(sound.Value, point);
        }
    }

    /// <summary>Per-spell volley impact throttle, independent of frame rate.</summary>
    public sealed class ImpactSoundHistory
    {
        private readonly Dictionary<byte, double> _next = new();
        public bool TryAccept(byte id, double now)
        {
            if (_next.TryGetValue(id, out var next) && now < next) return false;
            _next[id] = now + 0.08d;
            return true;
        }
        public void Clear() => _next.Clear();
    }
}
