using System;

namespace BuyucuArena.Elements
{
    /// <summary>Bit mask of the statuses currently affecting a target.</summary>
    [Flags]
    public enum StatusKind : byte
    {
        None = 0,
        Burning = 1,
        Wet = 2,
        Chilled = 4,
        Frozen = 8,
        Stunned = 16
    }

    /// <summary>Spell capabilities required by special reactions.</summary>
    [Flags]
    public enum SpellTags : byte
    {
        None = 0,
        Shatters = 1
    }
}
