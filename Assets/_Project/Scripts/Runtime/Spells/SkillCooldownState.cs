using System;
using System.Collections.Generic;
using BuyucuArena.Progression;

namespace BuyucuArena.Spells
{
    // Durations rather than client deadlines: snapshots replay on either tick clock.
    public sealed class SkillCooldownState
    {
        public struct SpellTime { public byte Id; public float Remaining; }
        public struct Snapshot { public float[] Slots; public List<SpellTime> Spells; }
        // Borrowed until the next Capture; FishNet serializes synchronously before reuse.
        private readonly List<SpellTime> _captureSpells = new(255);
        private readonly float[] _captureSlots = new float[6];
        private readonly float[] _slots = new float[6];
        private readonly float[] _spells = new float[256];
        public float Remaining(int slot, byte spell) => slot >= 0 && slot < 6
            ? Math.Max(_slots[slot], _spells[spell]) : 0f;
        public void Advance(float seconds)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds)) return;
            for (int i = 0; i < 6; i++) _slots[i] = Math.Max(0f, _slots[i] - seconds);
            for (int i = 1; i < 256; i++) _spells[i] = Math.Max(0f, _spells[i] - seconds);
        }
        public void Record(int slot, byte spell, float seconds)
        {
            if (slot < 0 || slot >= 6 || spell == 0) return;
            float remaining = Math.Max(Remaining(slot, spell), seconds);
            _slots[slot] = _spells[spell] = remaining;
        }
        public void Change(int slot, byte previous, byte next)
        {
            float remaining = SkillTreeRules.CooldownAfterChange(
                Math.Max(Remaining(slot, previous), _spells[next]));
            _slots[slot] = remaining;
            if (previous != 0) _spells[previous] = Math.Max(_spells[previous], remaining);
            if (next != 0) _spells[next] = Math.Max(_spells[next], remaining);
        }
        public Snapshot Capture()
        {
            _captureSpells.Clear();
            for (int i = 1; i < 256; i++)
                if (_spells[i] > 0f) _captureSpells.Add(new SpellTime { Id = (byte)i, Remaining = _spells[i] });
            Array.Copy(_slots, _captureSlots, 6);
            return new Snapshot { Slots = _captureSlots, Spells = _captureSpells };
        }
        public void Restore(Snapshot snapshot)
        {
            Array.Clear(_slots, 0, _slots.Length);
            Array.Clear(_spells, 0, _spells.Length);
            if (snapshot.Slots != null) Array.Copy(snapshot.Slots, _slots, Math.Min(6, snapshot.Slots.Length));
            if (snapshot.Spells != null)
                foreach (var spell in snapshot.Spells) _spells[spell.Id] = spell.Remaining;
        }
        public void Reset() => Restore(default);
    }
}
